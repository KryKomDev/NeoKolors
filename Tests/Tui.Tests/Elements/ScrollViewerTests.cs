// NeoKolors.Test
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

public class ScrollViewerTests {
    [Fact]
    public void ScrollViewer_Measure_MeasuresUnconstrainedInScrollableDimensions() {
        // Child text has 10 lines
        var content = new Text(new AnsiString("1\n2\n3\n4\n5\n6\n7\n8\n9\n10"));

        var scroller = new ScrollViewer(content) {
            VerticalScrollBarVisibility   = ScrollBarVisibility.AUTO,
            HorizontalScrollBarVisibility = ScrollBarVisibility.DISABLED
        };

        var size = scroller.Measure(new LayoutContext(new Size2D(10, 5), new Size2D(80, 24)));

        Assert.Equal(10, scroller.ContentHeight);
        Assert.Equal(10, size.X);
        Assert.Equal(5,  size.Y);
    }

    [Fact]
    public void ScrollViewer_Render_NoOverflow_NoScrollBar() {
        var content = new Text(new AnsiString("Hello\nWorld"));

        var scroller = new ScrollViewer(content) {
            VerticalScrollBarVisibility = ScrollBarVisibility.AUTO
        };

        using var canvas  = new NKCharCanvas(10, 5);
        var       context = new RenderContext(canvas);

        scroller.Render(context, new Size2D(10, 5));

        // Content fits in 5 rows -> no scrollbar needed, right column should not have track char
        Assert.NotEqual('│', canvas.Data[9, 0].Char);
        Assert.Equal('H', canvas.Data[0, 0].Char);
        Assert.Equal('W', canvas.Data[0, 1].Char);
    }

    [Fact]
    public void ScrollViewer_Render_VerticalOverflow_DisplaysScrollBarAndClipsContent() {
        var content = new Text(new AnsiString("Line0\nLine1\nLine2\nLine3\nLine4\nLine5\nLine6\nLine7\nLine8\nLine9"));

        var scroller = new ScrollViewer(content) {
            VerticalScrollBarVisibility = ScrollBarVisibility.AUTO
        };

        using var canvas  = new NKCharCanvas(10, 4);
        var       context = new RenderContext(canvas);

        scroller.Render(context, new Size2D(10, 4));

        // Viewport height = 4, Content height = 10 -> vertical scrollbar on column 9
        Assert.Equal(10, scroller.ContentHeight);
        Assert.Equal(9,  scroller.ViewportWidth);
        Assert.Equal(4,  scroller.ViewportHeight);

        // Column 9 should have scrollbar track or thumb characters
        var hasScrollbarChars = canvas.Data[9, 0].Char is '│' or '█' &&
            canvas.Data[9, 1].Char is '│' or '█';

        Assert.True(hasScrollbarChars);

        // Viewport should display lines 0 to 3
        Assert.Equal('L', canvas.Data[0, 0].Char);
        Assert.Equal('0', canvas.Data[4, 0].Char);
        Assert.Equal('L', canvas.Data[0, 1].Char);
        Assert.Equal('1', canvas.Data[4, 1].Char);
        Assert.Equal('L', canvas.Data[0, 2].Char);
        Assert.Equal('2', canvas.Data[4, 2].Char);
        Assert.Equal('L', canvas.Data[0, 3].Char);
        Assert.Equal('3', canvas.Data[4, 3].Char);
    }

    [Fact]
    public void ScrollViewer_Render_Scrolled_ClipsOffscreenContent() {
        var content = new Text(new AnsiString("Line0\nLine1\nLine2\nLine3\nLine4\nLine5\nLine6\nLine7\nLine8\nLine9"));

        var scroller = new ScrollViewer(content) {
            VerticalScrollBarVisibility = ScrollBarVisibility.AUTO
        };

        // Scroll down by 2 lines
        scroller.ScrollTo(0, 2);

        using var canvas  = new NKCharCanvas(10, 3);
        var       context = new RenderContext(canvas);

        scroller.Render(context, new Size2D(10, 3));

        // Viewport row 0 should now show Line2
        Assert.Equal('L', canvas.Data[0, 0].Char);
        Assert.Equal('2', canvas.Data[4, 0].Char);

        // Viewport row 1 should show Line3
        Assert.Equal('L', canvas.Data[0, 1].Char);
        Assert.Equal('3', canvas.Data[4, 1].Char);

        // Viewport row 2 should show Line4
        Assert.Equal('L', canvas.Data[0, 2].Char);
        Assert.Equal('4', canvas.Data[4, 2].Char);
    }

    [Fact]
    public void ScrollViewer_HorizontalScroll_DisplaysHorizontalScrollBar() {
        var content = new Text(new AnsiString("VERY_LONG_SINGLE_LINE_OF_CONTENT_THAT_EXCEEDS_WIDTH"));

        var scroller = new ScrollViewer(content) {
            HorizontalScrollBarVisibility = ScrollBarVisibility.AUTO,
            VerticalScrollBarVisibility   = ScrollBarVisibility.DISABLED
        };

        using var canvas  = new NKCharCanvas(15, 3);
        var       context = new RenderContext(canvas);

        scroller.Render(context, new Size2D(15, 3));

        // Horizontal scrollbar should be rendered on bottom row (y = 2)
        var hasHScrollChars = canvas.Data[0, 2].Char is '─' or '█' &&
            canvas.Data[1, 2].Char is '─' or '█';

        Assert.True(hasHScrollChars);
    }

    [Fact]
    public void ScrollViewer_BothScrollBars_CornerJunction() {
        var content = new Text(new AnsiString("VERY_LONG_LINE_0\nVERY_LONG_LINE_1\nVERY_LONG_LINE_2\nVERY_LONG_LINE_3\nVERY_LONG_LINE_4"));

        var scroller = new ScrollViewer(content) {
            HorizontalScrollBarVisibility = ScrollBarVisibility.AUTO,
            VerticalScrollBarVisibility   = ScrollBarVisibility.AUTO
        };

        using var canvas  = new NKCharCanvas(10, 3);
        var       context = new RenderContext(canvas);

        scroller.Render(context, new Size2D(10, 3));

        // Bottom-right corner (9, 2) should have corner junction char
        Assert.Equal('┘', canvas.Data[9, 2].Char);
    }

    [Fact]
    public void ScrollViewer_ScrollTo_ClampsToBounds() {
        var content = new Text(new AnsiString("1\n2\n3\n4\n5"));

        var scroller = new ScrollViewer(content) {
            VerticalScrollBarVisibility = ScrollBarVisibility.AUTO
        };

        using var canvas  = new NKCharCanvas(10, 3);
        var       context = new RenderContext(canvas);

        scroller.Render(context, new Size2D(10, 3));

        // Content height = 5, Viewport height = 3 -> MaxScrollY = 2
        Assert.Equal(2, scroller.MaxScrollY);

        // Scroll past bounds
        scroller.ScrollTo(0, 50);
        Assert.Equal(2, scroller.ScrollY.AsT);

        // Scroll negative
        scroller.ScrollTo(0, -10);
        Assert.Equal(0, scroller.ScrollY.AsT);

        // ScrollBy
        scroller.ScrollBy(0, 1);
        Assert.Equal(1, scroller.ScrollY.AsT);

        scroller.ScrollToBottom();
        Assert.Equal(2, scroller.ScrollY.AsT);

        scroller.ScrollToTop();
        Assert.Equal(0, scroller.ScrollY.AsT);
    }

    [Fact]
    public void ScrollViewer_WheelEvent_UpdatesScrollPosition() {
        var content = new Text(new AnsiString("0\n1\n2\n3\n4\n5\n6\n7\n8\n9"));

        var scroller = new ScrollViewer(content) {
            VerticalScrollBarVisibility = ScrollBarVisibility.AUTO,
            WheelDelta                  = 2
        };

        using var canvas  = new NKCharCanvas(10, 4);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        scroller.Render(context, new Size2D(10, 4));

        var hits = hitMap.HitTest(new Point2D(2, 2));
        Assert.NotEmpty(hits);

        var target = hits[0];
        Assert.NotNull(target.OnScroll);

        // Wheel down
        var wheelDownArgs = new ElementMouseEventArgs(
            MouseButton.WHEEL_DOWN,
            new Point2D(2, 2),
            new Point2D(2, 2),
            KeyModifiers.NONE,
            true,
            false,
            false,
            false,
            false,
            target.Element
        );

        target.OnScroll(wheelDownArgs);
        Assert.True(wheelDownArgs.Handled);
        Assert.Equal(2, scroller.ScrollY.AsT);

        // Wheel up
        var wheelUpArgs = new ElementMouseEventArgs(
            MouseButton.WHEEL_UP,
            new Point2D(2, 2),
            new Point2D(2, 2),
            KeyModifiers.NONE,
            true,
            false,
            false,
            false,
            false,
            target.Element
        );

        target.OnScroll(wheelUpArgs);
        Assert.True(wheelUpArgs.Handled);
        Assert.Equal(0, scroller.ScrollY.AsT);
    }

    [Fact]
    public void ScrollViewer_WheelEvent_WithShift_ScrollsHorizontally() {
        var content = new Text(new AnsiString("LONG_LINE_CONTENT_HERE_XYZ_123456789"));

        var scroller = new ScrollViewer(content) {
            HorizontalScrollBarVisibility = ScrollBarVisibility.AUTO,
            VerticalScrollBarVisibility   = ScrollBarVisibility.DISABLED,
            WheelDelta                    = 3
        };

        using var canvas  = new NKCharCanvas(10, 3);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        scroller.Render(context, new Size2D(10, 3));

        var hits = hitMap.HitTest(new Point2D(2, 1));
        Assert.NotEmpty(hits);

        var target = hits[0];
        Assert.NotNull(target.OnScroll);

        var shiftWheelDown = new ElementMouseEventArgs(
            MouseButton.WHEEL_DOWN,
            new Point2D(2, 1),
            new Point2D(2, 1),
            KeyModifiers.SHIFT,
            true,
            false,
            false,
            false,
            false,
            target.Element
        );

        target.OnScroll(shiftWheelDown);
        Assert.True(shiftWheelDown.Handled);
        Assert.Equal(3, scroller.ScrollX.AsT);
    }

    [Fact]
    public void ScrollViewer_ChildHitTargets_ClippedAndOffsetByScroll() {
        var clicked = false;
        var button  = Button.FromText("CLICK", _ => clicked = true);

        // Put button in a tall column so content exceeds viewport height
        var tallList = Flex.Column(button, new Text(new AnsiString("1\n2\n3\n4\n5\n6\n7\n8\n9\n10")));

        var scroller = new ScrollViewer(tallList) {
            VerticalScrollBarVisibility = ScrollBarVisibility.AUTO
        };

        using var canvas  = new NKCharCanvas(15, 6);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        // Render at scroll = 0
        scroller.Render(context, new Size2D(15, 6));

        // Button should be hit testable near top left (e.g. at (2, 1))
        var hitsAtZero = hitMap.HitTest(new Point2D(2, 1));
        Assert.Contains(hitsAtZero, h => h.OnClick != null);

        // Click it to verify handler works
        hitsAtZero.First(h => h.OnClick != null).OnClick!(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(2, 1),
                new Point2D(2, 1),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                button
            )
        );

        Assert.True(clicked);

        // Now scroll down by 5 rows so button (height 3) is pushed completely offscreen above
        scroller.ScrollTo(0, 5);
        var hitMapScrolled  = new HitMap();
        var contextScrolled = new RenderContext(canvas, hitMapScrolled);
        scroller.Render(contextScrolled, new Size2D(15, 6));

        // Point (2, 1) should no longer hit the button's OnClick
        var hitsScrolled = hitMapScrolled.HitTest(new Point2D(2, 1));
        Assert.DoesNotContain(hitsScrolled, h => h.OnClick != null);
    }

    [Fact]
    public void ScrollViewerExtensions_AsScrollable_CreatesConfiguredScrollViewer() {
        var text     = new Text(new AnsiString("Test"));
        var scroller = text.AsScrollable(ScrollBarVisibility.VISIBLE, ScrollBarVisibility.AUTO, 5);

        Assert.Same(text, scroller.Element.AsT);
        Assert.Equal(ScrollBarVisibility.VISIBLE, scroller.VerticalScrollBarVisibility.AsT);
        Assert.Equal(ScrollBarVisibility.AUTO,    scroller.HorizontalScrollBarVisibility.AsT);
        Assert.Equal(5,                           scroller.WheelDelta.AsT);
    }

    [Fact]
    public void ScrollViewer_ExternalScrollYSignal_PersistsAcrossRecreationAndUpdates() {
        var externalSignal = new Signal<int>(0);
        var content        = new Text(new AnsiString("Line1\nLine2\nLine3\nLine4\nLine5\nLine6\nLine7\nLine8\nLine9\nLine10"));

        // Frame 1
        var       scroller1 = new ScrollViewer(content, scrollY: externalSignal, wheelDelta: 3);
        using var canvas    = new NKCharCanvas(10, 4);
        var       hitMap1   = new HitMap();
        var       context1  = new RenderContext(canvas, hitMap1);
        scroller1.Render(context1, new Size2D(10, 4));

        var hits   = hitMap1.HitTest(new Point2D(2, 2));
        var target = Assert.Single(hits);
        Assert.NotNull(target.OnScroll);

        // Wheel down
        var wheelDownArgs = new ElementMouseEventArgs(
            MouseButton.WHEEL_DOWN,
            new Point2D(2, 2),
            new Point2D(2, 2),
            KeyModifiers.NONE,
            true,
            false,
            false,
            false,
            false,
            target.Element
        );

        target.OnScroll(wheelDownArgs);
        Assert.True(wheelDownArgs.Handled);
        Assert.Equal(3, externalSignal.Value);

        // Frame 2: Recreated with same external signal
        var scroller2 = new ScrollViewer(content, scrollY: externalSignal, wheelDelta: 3);
        Assert.Equal(3, scroller2.ScrollY.AsT);

        var hitMap2  = new HitMap();
        var context2 = new RenderContext(canvas, hitMap2);
        scroller2.Render(context2, new Size2D(10, 4));

        // Canvas should show Line4 at top row (offset 3)
        Assert.Equal('L', canvas.Data[0, 0].Char);
        Assert.Equal('4', canvas.Data[4, 0].Char);
    }

    [Fact]
    public void ScrollViewer_InFlex_WithBasisZero_FooterIsVisibleAtBottom() {
        var header       = new Text(new AnsiString("HEADER"));
        var footer       = new Text(new AnsiString("FOOTER"));
        var content      = new Text(new AnsiString(string.Join("\n", System.Linq.Enumerable.Range(0, 50).Select(i => $"Row{i}"))));
        var scrollViewer = new ScrollViewer(content);

        var root = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 1,
            children: new IElement[] {
                header,
                Flex.Item(scrollViewer, 1, Dimension.Chars(0)),
                footer
            }
        );

        using var canvas  = new NKCharCanvas(20, 10);
        var       context = new RenderContext(canvas);
        root.Render(context, new Size2D(20, 10));

        // Header at y = 0
        Assert.Equal('H', canvas.Data[0, 0].Char);

        // Gap at y = 1
        Assert.Equal(' ', canvas.Data[0, 1].Char);

        // ScrollViewer at y = 2..7 (height 6)
        Assert.Equal('R', canvas.Data[0, 2].Char);
        Assert.Equal('0', canvas.Data[3, 2].Char);

        // Gap at y = 8
        Assert.Equal(' ', canvas.Data[0, 8].Char);

        // Footer docked at bottom y = 9
        Assert.Equal('F', canvas.Data[0, 9].Char);
        Assert.Equal('O', canvas.Data[1, 9].Char);
        Assert.Equal('O', canvas.Data[2, 9].Char);
        Assert.Equal('T', canvas.Data[3, 9].Char);
        Assert.Equal('E', canvas.Data[4, 9].Char);
        Assert.Equal('R', canvas.Data[5, 9].Char);
    }
}