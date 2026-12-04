// NeoKolors.Test
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Core.Tests;

public class RenderContextClippingTests {
    [Fact]
    public void Draw_AnsiString_CompletelyOutsideClip_DoesNotDraw() {
        using var canvas  = new NKCharCanvas(10, 10);
        var       context = new RenderContext(canvas);

        using (context.PushClip(new Rect2D(2, 2, 8, 8))) {
            // Above clip
            context.Draw(new AnsiString("TOP"), 0, 0, 0);

            // Below clip
            context.Draw(new AnsiString("BOTTOM"), 0, 9, 0);

            // Left of clip
            context.Draw(new AnsiString("L"), 0, 3, 0);

            // Right of clip
            context.Draw(new AnsiString("R"), 8, 3, 0);
        }

        // None of these should have reached the canvas
        Assert.Equal(' ', canvas.Data[0, 0].Char);
        Assert.Equal(' ', canvas.Data[0, 9].Char);
        Assert.Equal(' ', canvas.Data[0, 3].Char);
        Assert.Equal(' ', canvas.Data[8, 3].Char);
    }

    [Fact]
    public void Draw_AnsiString_PartiallyInsideClip_ClipsHorizontally() {
        using var canvas  = new NKCharCanvas(10, 10);
        var       context = new RenderContext(canvas);

        using (context.PushClip(new Rect2D(3, 3, 7, 7))) {
            // String starts at x=1, length 8 ("ABCDEFGH"). Range [1, 9)
            // Clip is [3, 7). Only indices 3, 4, 5, 6 ("CDEF") should be drawn.
            context.Draw(new AnsiString("ABCDEFGH"), 1, 3, 0);
        }

        Assert.Equal(' ', canvas.Data[1, 3].Char);
        Assert.Equal(' ', canvas.Data[2, 3].Char);
        Assert.Equal('C', canvas.Data[3, 3].Char);
        Assert.Equal('D', canvas.Data[4, 3].Char);
        Assert.Equal('E', canvas.Data[5, 3].Char);
        Assert.Equal('F', canvas.Data[6, 3].Char);
        Assert.Equal(' ', canvas.Data[7, 3].Char);
        Assert.Equal(' ', canvas.Data[8, 3].Char);
    }

    [Fact]
    public void Draw_AnsiString_Multiline_ClipsVerticallyAndHorizontally() {
        using var canvas  = new NKCharCanvas(10, 10);
        var       context = new RenderContext(canvas);

        // Clip viewport [2, 2, 6, 5) -> X in [2, 6), Y in [2, 5)
        using (context.PushClip(new Rect2D(2, 2, 6, 5))) {
            var multiline = new AnsiString("ROW0_XXXX\nROW1_YYYY\nROW2_ZZZZ\nROW3_WWWW\nROW4_QQQQ");

            // Render at y=1 -> ROW0 is at y=1 (outside clip)
            // ROW1 is at y=2 (inside), ROW2 is at y=3 (inside), ROW3 is at y=4 (inside)
            // ROW4 is at y=5 (outside)
            context.Draw(multiline, 0, 1, 0);
        }

        // y=1 is clipped out
        Assert.Equal(' ', canvas.Data[2, 1].Char);

        // y=2 is ROW1_YYYY -> characters at x in [2, 6) should be "W1_Y"
        Assert.Equal('W', canvas.Data[2, 2].Char);
        Assert.Equal('1', canvas.Data[3, 2].Char);
        Assert.Equal('_', canvas.Data[4, 2].Char);
        Assert.Equal('Y', canvas.Data[5, 2].Char);
        Assert.Equal(' ', canvas.Data[6, 2].Char); // x=6 clipped out

        // y=5 is ROW4 -> clipped out
        Assert.Equal(' ', canvas.Data[2, 5].Char);
    }

    [Fact]
    public void DrawHorizontalLine_ClippedToViewport() {
        using var canvas  = new NKCharCanvas(10, 10);
        var       context = new RenderContext(canvas);

        using (context.PushClip(new Rect2D(2, 2, 6, 6))) {
            var ch = new AnsiChar('=', NKStyle.Default);
            context.DrawHorizontalLine(ch, 0, 3, 10, 0);
        }

        Assert.Equal(' ', canvas.Data[0, 3].Char);
        Assert.Equal(' ', canvas.Data[1, 3].Char);
        Assert.Equal('=', canvas.Data[2, 3].Char);
        Assert.Equal('=', canvas.Data[3, 3].Char);
        Assert.Equal('=', canvas.Data[4, 3].Char);
        Assert.Equal('=', canvas.Data[5, 3].Char);
        Assert.Equal(' ', canvas.Data[6, 3].Char);
    }

    [Fact]
    public void DrawVerticalLine_ClippedToViewport() {
        using var canvas  = new NKCharCanvas(10, 10);
        var       context = new RenderContext(canvas);

        using (context.PushClip(new Rect2D(2, 2, 6, 6))) {
            var ch = new AnsiChar('|', NKStyle.Default);
            context.DrawVerticalLine(ch, 3, 0, 10, 0);
        }

        Assert.Equal(' ', canvas.Data[3, 0].Char);
        Assert.Equal(' ', canvas.Data[3, 1].Char);
        Assert.Equal('|', canvas.Data[3, 2].Char);
        Assert.Equal('|', canvas.Data[3, 3].Char);
        Assert.Equal('|', canvas.Data[3, 4].Char);
        Assert.Equal('|', canvas.Data[3, 5].Char);
        Assert.Equal(' ', canvas.Data[3, 6].Char);
    }

    [Fact]
    public void DrawRect_ClippedToViewport() {
        using var canvas  = new NKCharCanvas(10, 10);
        var       context = new RenderContext(canvas);

        using (context.PushClip(new Rect2D(2, 2, 5, 5))) {
            var ch = new AnsiChar('#', NKStyle.Default);
            context.DrawRect(ch, 0, 0, 10, 10, 0);
        }

        // Inside clip [2, 5) x [2, 5)
        for (var x = 0; x < 10; x++)
        for (var y = 0; y < 10; y++)
            if (x is >= 2 and < 5 && y is >= 2 and < 5)
                Assert.Equal('#', canvas.Data[x, y].Char);
            else
                Assert.Equal(' ', canvas.Data[x, y].Char);
    }

    [Fact]
    public void AllowOverflow_BypassesClip() {
        using var canvas  = new NKCharCanvas(10, 10);
        var       context = new RenderContext(canvas);

        using (context.PushClip(new Rect2D(3, 3, 7, 7))) {
            using (context.PushUnclipped()) {
                context.Draw(new AnsiString("OVERFLOW"), 0, 1, 0);
            }
        }

        Assert.Equal('O', canvas.Data[0, 1].Char);
        Assert.Equal('V', canvas.Data[1, 1].Char);
    }
}