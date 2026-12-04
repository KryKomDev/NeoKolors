// NeoKolors
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

public class SelectionGroupTests {

    private class MockHighlightableElement : IHighlightableElement {
        public bool IsHighlighted        { get; private set; }
        public int  HighlightChangeCount { get; private set; }

        public void SetHighlighted(bool highlighted) {
            IsHighlighted = highlighted;
            HighlightChangeCount++;
        }

        public Size2D Measure(LayoutContext context)                => new(10, 1);
        public void   Render(RenderContext  context, Size2D parent) { }
    }

    private static KeyEventArgs MakeKey(KeyCode code, KeyModifiers mod = KeyModifiers.NONE, char ch = '\0') => new(code, mod, ch, true);

    [Fact]
    public void SelectionGroup_ArrowNavigation_UpdatesHighlightedIndexAndNotifiesElement() {
        var item0 = new MockHighlightableElement();
        var item1 = new MockHighlightableElement();
        var item2 = new MockHighlightableElement();

        var group = new SelectionGroup(item0, item1, item2);
        group.Focus();

        // Initially focuses item 0
        Assert.Equal(0, group.HighlightedIndex.AsT);
        Assert.True(item0.IsHighlighted);
        Assert.False(item1.IsHighlighted);

        // Arrow Down moves to item 1
        var handledDown = group.HandleKey(MakeKey(KeyCode.ARROW_DOWN));
        Assert.True(handledDown);
        Assert.Equal(1, group.HighlightedIndex.AsT);
        Assert.False(item0.IsHighlighted);
        Assert.True(item1.IsHighlighted);

        // Arrow Down moves to item 2
        group.HandleKey(MakeKey(KeyCode.ARROW_DOWN));
        Assert.Equal(2, group.HighlightedIndex.AsT);
        Assert.False(item1.IsHighlighted);
        Assert.True(item2.IsHighlighted);

        // Arrow Up moves back to item 1
        var handledUp = group.HandleKey(MakeKey(KeyCode.ARROW_UP));
        Assert.True(handledUp);
        Assert.Equal(1, group.HighlightedIndex.AsT);
        Assert.True(item1.IsHighlighted);
        Assert.False(item2.IsHighlighted);
    }

    [Fact]
    public void SelectionGroup_WrapNavigation_WrapsAroundWhenEnabled() {
        var item0 = new MockHighlightableElement();
        var item1 = new MockHighlightableElement();

        var group = new SelectionGroup(item0, item1) { WrapNavigation = true };
        group.Focus();

        Assert.Equal(0, group.HighlightedIndex.AsT);

        // Arrow Up from 0 wraps to 1
        group.HandleKey(MakeKey(KeyCode.ARROW_UP));
        Assert.Equal(1, group.HighlightedIndex.AsT);

        // Arrow Down from 1 wraps back to 0
        group.HandleKey(MakeKey(KeyCode.ARROW_DOWN));
        Assert.Equal(0, group.HighlightedIndex.AsT);
    }

    [Fact]
    public void SelectionGroup_WrapNavigation_DoesNotWrapWhenDisabled() {
        var item0 = new MockHighlightableElement();
        var item1 = new MockHighlightableElement();

        var group = new SelectionGroup(item0, item1) { WrapNavigation = false };
        group.Focus();

        Assert.Equal(0, group.HighlightedIndex.AsT);

        // Arrow Up from 0 does not wrap and returns false
        var handledUp = group.HandleKey(MakeKey(KeyCode.ARROW_UP));
        Assert.False(handledUp);
        Assert.Equal(0, group.HighlightedIndex.AsT);

        // Move to last
        group.HandleKey(MakeKey(KeyCode.ARROW_DOWN));
        Assert.Equal(1, group.HighlightedIndex.AsT);

        // Arrow Down from last does not wrap and returns false
        var handledDown = group.HandleKey(MakeKey(KeyCode.ARROW_DOWN));
        Assert.False(handledDown);
        Assert.Equal(1, group.HighlightedIndex.AsT);
    }

    [Fact]
    public void SelectionGroup_HomeAndEnd_JumpsToBoundaries() {
        var items = new IElement[] {
            new MockHighlightableElement(),
            new MockHighlightableElement(),
            new MockHighlightableElement(),
            new MockHighlightableElement()
        };

        var group = new SelectionGroup(items);
        group.Focus();
        Assert.Equal(0, group.HighlightedIndex.AsT);

        // End jumps to last (index 3)
        group.HandleKey(MakeKey(KeyCode.END));
        Assert.Equal(3, group.HighlightedIndex.AsT);

        // Home jumps to first (index 0)
        group.HandleKey(MakeKey(KeyCode.HOME));
        Assert.Equal(0, group.HighlightedIndex.AsT);
    }

    [Fact]
    public void SelectionGroup_SelectOnHighlight_AutomaticallySelects() {
        var items = new IElement[] {
            new MockHighlightableElement(),
            new MockHighlightableElement()
        };

        var group = new SelectionGroup(items) { SelectOnHighlight = true };
        group.Focus();

        Assert.Equal(0, group.SelectedIndex.AsT);

        group.HandleKey(MakeKey(KeyCode.ARROW_DOWN));
        Assert.Equal(1, group.HighlightedIndex.AsT);
        Assert.Equal(1, group.SelectedIndex.AsT);
    }

    [Fact]
    public void SelectionGroup_SpaceAndEnter_SelectsAndSubmits() {
        var item0 = new SelectableItem(new Text(new AnsiString("Option A")));
        var item1 = new SelectableItem(new Text(new AnsiString("Option B")));

        var group = new SelectionGroup(item0, item1);
        group.Focus();

        var       submittedIndex = -1;
        IElement? submittedItem  = null;

        group.Submitted += (idx, elem) => {
            submittedIndex = idx;
            submittedItem  = elem;
        };

        // Initially no item is selected
        Assert.Equal(-1, group.SelectedIndex.AsT);

        // Space selects current highlighted item (item 0)
        group.HandleKey(MakeKey(KeyCode.SPACE));
        Assert.Equal(0, group.SelectedIndex.AsT);
        Assert.True(item0.IsSelected.AsT);

        // Arrow Down to item 1
        group.HandleKey(MakeKey(KeyCode.ARROW_DOWN));
        Assert.Equal(1, group.HighlightedIndex.AsT);

        // Enter selects item 1 and triggers Submitted event
        group.HandleKey(MakeKey(KeyCode.ENTER));
        Assert.Equal(1, group.SelectedIndex.AsT);
        Assert.True(item1.IsSelected.AsT);
        Assert.False(item0.IsSelected.AsT);
        Assert.Equal(1, submittedIndex);
        Assert.Same(item1, submittedItem);
    }

    [Fact]
    public void SelectionGroup_ContentAutoDiscovery_FindsSelectableItems() {
        var btnA = Button.FromText("Button A");
        var btnB = Button.FromText("Button B");

        var container = new Flex(
            direction: FlexDirection.COLUMN,
            children: new IElement[] { btnA, btnB }
        );

        var group = new SelectionGroup(container);

        // Discovered items should be the 2 Buttons
        var items = group.SelectableItems;
        Assert.Equal(2, items.Count);
        Assert.Same(btnA, items[0]);
        Assert.Same(btnB, items[1]);

        group.Focus();
        Assert.True(btnA.IsHighlighted);

        group.HandleKey(MakeKey(KeyCode.ARROW_DOWN));
        Assert.True(btnB.IsHighlighted);
        Assert.False(btnA.IsHighlighted);
    }

    [Fact]
    public void SelectionGroup_FocusTreeWalker_ActsAsSingleTabStop() {
        var btnBefore = Button.FromText("Before");
        var item0     = new SelectableItem(new Text(new AnsiString("Item 0")));
        var item1     = new SelectableItem(new Text(new AnsiString("Item 1")));
        var group     = new SelectionGroup(item0, item1);
        var btnAfter  = Button.FromText("After");

        var root = new Flex(
            direction: FlexDirection.COLUMN,
            children: new IElement[] { btnBefore, group, btnAfter }
        );

        var focusables = new List<IFocusableElement>();
        FocusTreeWalker.CollectFocusables(root, focusables);

        // Should collect: btnBefore, group, btnAfter (3 elements, not 5!)
        Assert.Equal(3, focusables.Count);
        Assert.Same(btnBefore, focusables[0]);
        Assert.Same(group,     focusables[1]);
        Assert.Same(btnAfter,  focusables[2]);
    }

    [Fact]
    public void SelectableItem_AppliesStylesWithoutForcedIndicator() {
        var text           = new Text(new AnsiString("Item Label"));
        var highlightFired = false;
        var selectionFired = false;

        var item = new SelectableItem(
            text,
            h => highlightFired = h,
            s => selectionFired = s
        );

        Assert.False(item.IsHighlighted.AsT);
        Assert.False(item.IsSelected.AsT);

        // Highlight notification
        ((IHighlightableElement)item).SetHighlighted(true);
        Assert.True(item.IsHighlighted.AsT);
        Assert.True(highlightFired);

        // Selection notification
        ((ISelectableElement)item).SetSelected(true);
        Assert.True(item.IsSelected.AsT);
        Assert.True(selectionFired);
    }

    [Fact]
    public void SelectableItem_WrappingFocusableChild_FocusesAndBlursOnHighlight() {
        var input = new TextInput();
        var item  = new SelectableItem(input);

        Assert.False(item.IsHighlighted.AsT);
        Assert.False(input.HasFocus);

        item.SetHighlighted(true);
        Assert.True(item.IsHighlighted.AsT);
        Assert.True(input.HasFocus);

        item.SetHighlighted(false);
        Assert.False(item.IsHighlighted.AsT);
        Assert.False(input.HasFocus);
    }

    [Fact]
    public void Button_ImplementsIHighlightableElement_UpdatesHighlight() {
        var btn = Button.FromText("Click Me");
        Assert.False(btn.IsHighlighted);

        btn.SetHighlighted(true);
        Assert.True(btn.IsHighlighted);

        btn.SetHighlighted(false);
        Assert.False(btn.IsHighlighted);
    }
}