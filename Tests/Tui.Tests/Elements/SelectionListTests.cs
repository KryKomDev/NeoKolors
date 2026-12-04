// NeoKolors.Test
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

public class SelectionListTests {

    [Fact]
    public void SelectionList_SingleMode_InitialSelectionAndMeasurement() {
        var list = new SelectionList(
            ["Alpha", "Beta", "Gamma"],
            SelectionMode.SINGLE
        );

        Assert.Equal(SelectionMode.SINGLE, list.Mode);
        Assert.Equal(-1,                   list.SelectedIndex.AsT);
        Assert.Null(list.SelectedItem.AsT);
        Assert.Equal(0, list.ActiveIndex.AsT);

        var screen        = new Size2D(80, 24);
        var layoutContext = new LayoutContext(screen, screen);
        var measured      = list.Measure(layoutContext);

        // Longest item is "Alpha" / "Gamma" (5 chars).
        // Cursor indicator "> " (2 chars) + Selected indicator "● " (2 chars) = 4 chars prefix.
        // Total width = 5 + 4 = 9 chars.
        // Height = 3 rows.
        Assert.Equal(9, measured.X);
        Assert.Equal(3, measured.Y);
    }

    [Fact]
    public void SelectionList_SingleMode_ArrowNavigationAndSelection() {
        string? changedSelection = null;

        var list = new SelectionList(
            ["First", "Second", "Third"],
            SelectionMode.SINGLE
        ) {
            OnSelectionChanged = item => changedSelection = item
        };

        list.Focus();
        Assert.True(list.HasFocus);
        Assert.Equal(0, list.ActiveIndex.AsT);

        // Navigate Down -> Second item
        var handledDown = list.HandleKey(new KeyEventArgs(KeyCode.ARROW_DOWN, KeyModifiers.NONE, '\0'));
        Assert.True(handledDown);
        Assert.Equal(1, list.ActiveIndex.AsT);

        // Press Space to select
        var handledSpace = list.HandleKey(new KeyEventArgs(KeyCode.SPACE, KeyModifiers.NONE, ' '));
        Assert.True(handledSpace);
        Assert.Equal(1,        list.SelectedIndex.AsT);
        Assert.Equal("Second", list.SelectedItem.AsT);
        Assert.Equal("Second", changedSelection);
        Assert.True(list.IsSelectedAt(1));
        Assert.False(list.IsSelectedAt(0));
        Assert.False(list.IsSelectedAt(2));
    }

    [Fact]
    public void SelectionList_MultipleMode_ToggleAndSelectMultiple() {
        var list = new SelectionList(
            ["Red", "Green", "Blue"],
            SelectionMode.MULTIPLE
        ) {
            OnMultipleSelectionChanged = items => _ = items
        };

        list.Focus();

        // ActiveIndex = 0 (Red). Press Space -> Select Red
        list.HandleKey(new KeyEventArgs(KeyCode.SPACE, KeyModifiers.NONE, ' '));
        Assert.True(list.IsSelectedAt(0));
        Assert.True(list.IsSelected("Red"));
        Assert.Single(list.SelectedItems.AsT);
        Assert.Equal("Red", list.SelectedItems.AsT[0]);

        // Move to Blue (index 2)
        list.HandleKey(new KeyEventArgs(KeyCode.ARROW_DOWN, KeyModifiers.NONE, '\0'));
        list.HandleKey(new KeyEventArgs(KeyCode.ARROW_DOWN, KeyModifiers.NONE, '\0'));
        Assert.Equal(2, list.ActiveIndex.AsT);

        // Press Space -> Select Blue
        list.HandleKey(new KeyEventArgs(KeyCode.SPACE, KeyModifiers.NONE, ' '));
        Assert.True(list.IsSelectedAt(2));
        Assert.Equal(2, list.SelectedItems.AsT.Count);
        Assert.Contains("Red",  list.SelectedItems.AsT);
        Assert.Contains("Blue", list.SelectedItems.AsT);

        // Press Space again on Blue -> Deselect Blue
        list.HandleKey(new KeyEventArgs(KeyCode.SPACE, KeyModifiers.NONE, ' '));
        Assert.False(list.IsSelectedAt(2));
        Assert.Single(list.SelectedItems.AsT);
        Assert.Equal("Red", list.SelectedItems.AsT[0]);
    }

    [Fact]
    public void SelectionList_KeyboardNavigation_SkipsDisabledItems() {
        var items = new SelectionItem<string>[] {
            new("Item 0", "Item 0"),
            new("Item 1", "Item 1", isEnabled: false),
            new("Item 2", "Item 2")
        };

        var list = new SelectionList<string>(items);
        list.Focus();
        Assert.Equal(0, list.ActiveIndex.AsT);

        // Move Down: should skip index 1 and jump directly to index 2
        list.HandleKey(new KeyEventArgs(KeyCode.ARROW_DOWN, KeyModifiers.NONE, '\0'));
        Assert.Equal(2, list.ActiveIndex.AsT);

        // Move Up: should skip index 1 and jump back to index 0
        list.HandleKey(new KeyEventArgs(KeyCode.ARROW_UP, KeyModifiers.NONE, '\0'));
        Assert.Equal(0, list.ActiveIndex.AsT);
    }

    [Fact]
    public void SelectionList_KeyboardNavigation_WrapAndHomeEnd() {
        var list = new SelectionList("One", "Two", "Three");
        list.Focus();

        // Move Up from 0 wraps to 2
        list.HandleKey(new KeyEventArgs(KeyCode.ARROW_UP, KeyModifiers.NONE, '\0'));
        Assert.Equal(2, list.ActiveIndex.AsT);

        // Move Down from 2 wraps to 0
        list.HandleKey(new KeyEventArgs(KeyCode.ARROW_DOWN, KeyModifiers.NONE, '\0'));
        Assert.Equal(0, list.ActiveIndex.AsT);

        // End jumps to 2
        list.HandleKey(new KeyEventArgs(KeyCode.END, KeyModifiers.NONE, '\0'));
        Assert.Equal(2, list.ActiveIndex.AsT);

        // Home jumps to 0
        list.HandleKey(new KeyEventArgs(KeyCode.HOME, KeyModifiers.NONE, '\0'));
        Assert.Equal(0, list.ActiveIndex.AsT);
    }

    [Fact]
    public void SelectionList_MultipleMode_SelectAllAndDeselectAll() {
        var items = new SelectionItem<string>[] {
            new("A", "A"),
            new("B", "B", isEnabled: false), // Disabled
            new("C", "C")
        };

        var list = new SelectionList<string>(items, SelectionMode.MULTIPLE);
        list.Focus();

        // Ctrl + A -> Select all enabled (A and C)
        var handledSelectAll = list.HandleKey(new KeyEventArgs(KeyCode.A, KeyModifiers.LEFT_CTRL, 'a'));
        Assert.True(handledSelectAll);
        Assert.True(list.IsSelectedAt(0));
        Assert.False(list.IsSelectedAt(1));
        Assert.True(list.IsSelectedAt(2));
        Assert.Equal(2, list.SelectedItems.AsT.Count);

        // Ctrl + D -> Deselect all
        var handledDeselectAll = list.HandleKey(new KeyEventArgs(KeyCode.D, KeyModifiers.LEFT_CTRL, 'd'));
        Assert.True(handledDeselectAll);
        Assert.Empty(list.SelectedItems.AsT);
    }

    [Fact]
    public void SelectionList_MouseInteraction_ClickSelectsAndAutoFocuses() {
        var list = new SelectionList("Item A", "Item B", "Item C") {
            AutoFocusOnClick = true
        };

        Assert.False(list.HasFocus);

        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        using var canvas  = new NKCharCanvas(20, 5);
        var       context = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        list.Render(context, new Size2D(20, 5));
        hitMap.Commit();

        // Click item B at y = 1 (down + up)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(3, 1), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(3, 1), true,  false));

        Assert.True(list.HasFocus);
        Assert.Equal(1,        list.ActiveIndex.AsT);
        Assert.Equal(1,        list.SelectedIndex.AsT);
        Assert.Equal("Item B", list.SelectedItem.AsT);
    }

    [Fact]
    public void SelectionList_MouseHover_HighlightsOnlyHoveredItem() {
        var items = new SelectionItem<string>[] {
            new("First", "First"),
            new("Second", "Second")
        };

        var list       = new SelectionList<string>(items);
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        using var canvas  = new NKCharCanvas(20, 5);
        var       context = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        list.Render(context, new Size2D(20, 5));
        hitMap.Commit();

        // 1. Hover over First item at (2, 0)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.RELEASE, KeyModifiers.NONE, new Point2D(2, 0), false, true));
        Assert.True(items[0].IsHovered.Value);
        Assert.False(items[1].IsHovered.Value);

        // 2. Move hover directly to Second item at (2, 1)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.RELEASE, KeyModifiers.NONE, new Point2D(2, 1), false, true));
        Assert.False(items[0].IsHovered.Value);
        Assert.True(items[1].IsHovered.Value);
    }

    [Fact]
    public void SelectionList_HorizontalOrientation_MeasurementAndNavigation() {
        var list = new SelectionList(
            ["Monospaced", "Variable"],
            orientation: SelectionOrientation.HORIZONTAL
        );

        var screen        = new Size2D(80, 24);
        var layoutContext = new LayoutContext(screen, screen);
        var measured      = list.Measure(layoutContext);

        // "Monospaced" = 10 chars + 4 prefix = 14.
        // "Variable" = 8 chars + 4 prefix = 12.
        // Gap = 2.
        // Total width = 14 + 12 + 2 = 28. Height = 1.
        Assert.Equal(28, measured.X);
        Assert.Equal(1,  measured.Y);

        list.Focus();
        Assert.Equal(0, list.ActiveIndex.AsT);

        // Right arrow navigates to next
        list.HandleKey(new KeyEventArgs(KeyCode.ARROW_RIGHT, KeyModifiers.NONE, '\0'));
        Assert.Equal(1, list.ActiveIndex.AsT);

        // Left arrow navigates back
        list.HandleKey(new KeyEventArgs(KeyCode.ARROW_LEFT, KeyModifiers.NONE, '\0'));
        Assert.Equal(0, list.ActiveIndex.AsT);
    }

    [Fact]
    public void SelectionList_VerticalScrolling_KeepsActiveIndexInViewport() {
        var items = new List<string>();

        for (var i = 0; i < 10; i++)
            items.Add($"Option {i}");

        var list = new SelectionList(items);
        list.Focus();

        using var canvas  = new NKCharCanvas(20, 3); // Viewport capacity = 3 rows
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        list.Render(context, new Size2D(20, 3));
        Assert.Equal(0, list.ScrollOffset);

        // Move down past visible capacity to item 4
        for (var i = 0; i < 4; i++)
            list.HandleKey(new KeyEventArgs(KeyCode.ARROW_DOWN, KeyModifiers.NONE, '\0'));

        Assert.Equal(4, list.ActiveIndex.AsT);

        canvas.Clean();
        list.Render(context, new Size2D(20, 3));

        // Scroll offset should have scrolled to keep item 4 in view: 4 - 3 + 1 = 2
        Assert.Equal(2, list.ScrollOffset);
    }

    [Fact]
    public void SelectionList_AliasesAndConvenienceFactories_WorkAsExpected() {
        var radioList = SelectionList.Radio("A", "B", "C");
        Assert.Equal(SelectionMode.SINGLE, radioList.Mode);
        Assert.Equal("● ",                 radioList.Style.AsT.SelectedIndicator);

        var checkList = SelectionList.Checkbox("X", "Y", "Z");
        Assert.Equal(SelectionMode.MULTIPLE, checkList.Mode);
        Assert.Equal("[✓] ",                 checkList.Style.AsT.SelectedIndicator);

        var itemSel = new ItemSelection("Alpha", "Beta");
        Assert.Equal(2,       itemSel.Items.Count);
        Assert.Equal("Alpha", itemSel.Items[0].Value);
    }

    [Fact]
    public void SelectionItem_HoldsCustomElement_MeasuresAndRendersElement() {
        var item1 = new SelectionItem<string>("id1", new Text(new AnsiString("Custom Header 1")));
        var item2 = SelectionItem.Create("id2", new Text(new AnsiString("Custom Header 2")));

        Assert.NotNull(item1.Content);
        Assert.NotNull(item2.Content);

        var       list    = new SelectionList<string>(item1, item2);
        using var canvas  = new NKCharCanvas(30, 5);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        list.Render(context, new Size2D(30, 5));

        // Verify canvas contains the custom text characters
        var row0Chars = new char[30];

        for (var x = 0; x < 30; x++)
            row0Chars[x] = canvas.Data[x, 0].Char;

        var row0Text = new string(row0Chars);
        Assert.Contains("Custom Header 1", row0Text);

        var row1Chars = new char[30];

        for (var x = 0; x < 30; x++)
            row1Chars[x] = canvas.Data[x, 1].Char;

        var row1Text = new string(row1Chars);
        Assert.Contains("Custom Header 2", row1Text);

        // Selection works as expected
        list.ToggleOrSelectAt(0);
        Assert.Equal("id1", list.SelectedItem.AsT);
    }

    [Fact]
    public void SelectionList_FromElements_CreatesAndSelectsElements() {
        var t1 = new Text(new AnsiString("Option Alpha"));
        var t2 = new Text(new AnsiString("Option Beta"));

        var list = SelectionList.FromElements(t1, t2);
        Assert.Equal(2, list.Items.Count);
        Assert.Same(t1, list.Items[0].Content);
        Assert.Same(t2, list.Items[1].Content);

        list.ToggleOrSelectAt(1);
        Assert.Same(t2, list.SelectedItem.AsT);
        Assert.True(list.IsSelected(t2));
    }
}