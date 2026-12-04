// NeoKolors
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

public class TreeViewTests {
    private static List<TreeViewItem<string>> BuildSampleTree() => [
        new(
            "lowercase",
            "lowercase",
            isBranch: true,
            isExpanded: true,
            children: [
                new TreeViewItem<string>("lowercase/a.nkg", "a.nkg"),
                new TreeViewItem<string>("lowercase/b.nkg", "b.nkg")
            ]
        ),
        new(
            "uppercase",
            "uppercase",
            isBranch: true,
            isExpanded: false,
            children: [
                new TreeViewItem<string>("uppercase/A.nkg", "A.nkg")
            ]
        ),
        new("readme.txt", "readme.txt", badge: "(unlinked)")
    ];

    [Fact]
    public void Measure_ReflectsVisibleExpandedNodesOnly() {
        var tree = new TreeView<string>(BuildSampleTree());
        var size = tree.Measure(new LayoutContext(new Size2D(40, 20), new Size2D(40, 20)));

        // lowercase (expanded -> a.nkg, b.nkg) + uppercase (collapsed) + readme.txt = 5 rows
        Assert.Equal(5, size.Y);
        Assert.True(size.X >= "readme.txt (unlinked)".Length);
    }

    [Fact]
    public void Render_DrawsTreeConnectorsCaretsAndBadges() {
        var       tree    = new TreeView<string>(BuildSampleTree());
        using var canvas  = new NKCharCanvas(40, 10);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        tree.Render(context, new Size2D(40, 10));

        // Row 0: ▼ lowercase
        Assert.Equal('▼', canvas.Data[0, 0].Char);
        Assert.Equal('l', canvas.Data[2, 0].Char);

        // Row 1: ├─  a.nkg
        Assert.Equal('├', canvas.Data[0, 1].Char);
        Assert.Equal('─', canvas.Data[1, 1].Char);

        // Row 2: └─  b.nkg
        Assert.Equal('└', canvas.Data[0, 2].Char);
        Assert.Equal('─', canvas.Data[1, 2].Char);

        // Row 3: ▶ uppercase
        Assert.Equal('▶', canvas.Data[0, 3].Char);

        // Row 4: readme.txt (unlinked)
        var row4Chars = new char[30];

        for (var x = 0; x < 30; x++)
            row4Chars[x] = canvas.Data[x, 4].Char;

        var row4Text = new string(row4Chars);
        Assert.Contains("readme.txt", row4Text);
        Assert.Contains("(unlinked)", row4Text);
    }

    [Fact]
    public void KeyboardNavigation_MovesExpandsCollapsesAndActivates() {
        var activated = new List<string>();
        var toggled   = new List<(string Value, bool Expanded)>();

        var roots = BuildSampleTree();

        var tree = new TreeView<string>(
            roots,
            onBranchToggled: (item, exp) => toggled.Add((item.Value, exp)),
            onItemActivated: item => activated.Add(item.Value)
        );

        var dispatcher = new ElementsKeyboardDispatcher { RootElement = tree };
        dispatcher.SetFocus(tree);
        Assert.True(tree.HasFocus);

        // Move down to a.nkg and activate
        Assert.True(dispatcher.Dispatch(new KeyEventArgs(KeyCode.ARROW_DOWN, KeyModifiers.NONE, '\0', true)));
        Assert.True(dispatcher.Dispatch(new KeyEventArgs(KeyCode.ENTER,      KeyModifiers.NONE, '\r', true)));
        Assert.Single(activated);
        Assert.Equal("lowercase/a.nkg", activated[0]);

        // Left from child jumps back to parent ("lowercase")
        Assert.True(dispatcher.Dispatch(new KeyEventArgs(KeyCode.ARROW_LEFT, KeyModifiers.NONE, '\0', true)));
        Assert.Equal(0, tree.ActiveIndex.AsT);

        // Left on expanded branch collapses it
        Assert.True(dispatcher.Dispatch(new KeyEventArgs(KeyCode.ARROW_LEFT, KeyModifiers.NONE, '\0', true)));
        Assert.False(roots[0].IsExpanded);
        Assert.Contains(("lowercase", false), toggled);

        // Down moves to collapsed "uppercase", Right expands it, Right enters A.nkg
        Assert.True(dispatcher.Dispatch(new KeyEventArgs(KeyCode.ARROW_DOWN,  KeyModifiers.NONE, '\0', true)));
        Assert.True(dispatcher.Dispatch(new KeyEventArgs(KeyCode.ARROW_RIGHT, KeyModifiers.NONE, '\0', true)));
        Assert.True(roots[1].IsExpanded);

        Assert.True(dispatcher.Dispatch(new KeyEventArgs(KeyCode.ARROW_RIGHT, KeyModifiers.NONE, '\0', true)));
        Assert.True(dispatcher.Dispatch(new KeyEventArgs(KeyCode.ENTER,       KeyModifiers.NONE, '\r', true)));
        Assert.Contains("uppercase/A.nkg", activated);
    }

    [Fact]
    public void MouseClick_SelectsLeafAndTogglesBranchAndFocusesTree() {
        var selected     = string.Empty;
        var expandedDirs = new HashSet<string> { "lowercase" };
        var roots        = BuildSampleTree();

        var tree = new TreeView<string>(
            roots,
            isItemExpanded: item => expandedDirs.Contains(item.Value),
            onBranchToggled: (item, exp) => {
                if (exp)
                    expandedDirs.Add(item.Value);
                else
                    expandedDirs.Remove(item.Value);
            },
            onSelectionChanged: item => selected = item.Value
        );

        using var canvas  = new NKCharCanvas(40, 10);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);
        tree.Render(context, new Size2D(40, 10));

        // Click row 1 (lowercase/a.nkg)
        var hits        = hitMap.HitTest(new Point2D(5, 1));
        var clickTarget = hits.First(h => h.OnClick != null);

        clickTarget.OnClick!(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(5, 1),
                new Point2D(5, 1),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                clickTarget.Element
            )
        );

        Assert.Equal("lowercase/a.nkg", selected);
        Assert.True(tree.HasFocus);

        // Click row 3 ("uppercase" branch) to expand it
        var branchHits  = hitMap.HitTest(new Point2D(4, 3));
        var branchClick = branchHits.First(h => h.OnClick != null);

        branchClick.OnClick!(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(4, 3),
                new Point2D(4, 3),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                branchClick.Element
            )
        );

        Assert.Contains("uppercase", expandedDirs);
    }

    [Fact]
    public void WheelScroll_AdvancesScrollOffset_AndPersistsAcrossRenders() {
        var manyNodes = System.Linq.Enumerable.Range(0, 20)
            .Select(i => new TreeViewItem<string>($"f{i:D2}.nkg", $"f{i:D2}.nkg"))
            .ToList();

        var scrollSignal = new Signal<int>(0);
        var tree         = new TreeView<string>(manyNodes, scrollOffset: scrollSignal);

        using var canvas  = new NKCharCanvas(30, 5);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);
        hitMap.Clear();
        tree.Render(context, new Size2D(30, 5));
        hitMap.Commit();

        var dispatcher = new ElementsMouseDispatcher();

        dispatcher.Dispatch(
            hitMap,
            new MouseEventArgs(
                MouseButton.WHEEL_DOWN,
                KeyModifiers.NONE,
                new Point2D(4, 2),
                false,
                false
            )
        );

        Assert.Equal(3, scrollSignal.Value);

        // Scrollbar track/thumb is rendered on the right edge (column 29)
        Assert.Contains(canvas.Data[29, 0].Char, new[] { '│', '█' });

        // Re-render without keyboard navigation must keep the wheel scroll offset
        hitMap.Clear();
        tree.Render(new RenderContext(canvas, hitMap), new Size2D(30, 5));
        hitMap.Commit();

        Assert.Equal(3,   scrollSignal.Value);
        Assert.Equal('3', canvas.Data[4, 0].Char); // Row 0 now renders f03.nkg ("  f03.nkg")
    }
}