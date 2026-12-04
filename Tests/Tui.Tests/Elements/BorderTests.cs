// NeoKolors.Test
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

using Metriks;
using Common;
using Core;

public class BorderTests {

    [Fact]
    public void Border_WithBackground_FillsInnerRegion() {
        var text = new Text(new AnsiString("OK"));

        var border = new Border(
            text,
            new Spacing(Dimension.Chars(1)),
            style: NKBorderStyle.GetAscii(),
            background: NKColor.FromRgb(255, 0, 0)
        );

        using var canvas        = new NKCharCanvas(8, 5);
        var       renderContext = new RenderContext(canvas);

        border.Render(renderContext, new Size2D(8, 5));

        // Border perimeter: (0,0) to (7,4)
        // Corners
        Assert.Equal('+', canvas.Data[0, 0].Char);
        Assert.Equal('+', canvas.Data[7, 0].Char);
        Assert.Equal('+', canvas.Data[0, 4].Char);
        Assert.Equal('+', canvas.Data[7, 4].Char);

        // Border lines should NOT have the inner background applied to the border characters
        Assert.NotEqual(NKColor.FromRgb(255, 0, 0), canvas.Data[0, 0].Style.BColor);
        Assert.NotEqual(NKColor.FromRgb(255, 0, 0), canvas.Data[1, 0].Style.BColor);

        // Child 'O', 'K' rendered at (2, 2) and (3, 2) because of padding (1, 1) + border (1, 1)
        Assert.Equal('O', canvas.Data[2, 2].Char);
        Assert.Equal('K', canvas.Data[3, 2].Char);

        // Inner region padding/background cells (e.g. row 1, row 3, and empty columns in row 2)
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[1, 1].Style.BColor);
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[2, 1].Style.BColor);
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[3, 1].Style.BColor);
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[4, 1].Style.BColor);
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[5, 1].Style.BColor);
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[6, 1].Style.BColor);

        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[1, 2].Style.BColor);
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[4, 2].Style.BColor);
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[5, 2].Style.BColor);
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[6, 2].Style.BColor);

        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[1, 3].Style.BColor);
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[2, 3].Style.BColor);
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[3, 3].Style.BColor);
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[4, 3].Style.BColor);
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[5, 3].Style.BColor);
        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas.Data[6, 3].Style.BColor);
    }

    [Fact]
    public void Border_WithoutBackground_DoesNotFillInnerRegion() {
        var text = new Text(new AnsiString("OK"));

        var border = new Border(
            text,
            style: NKBorderStyle.GetAscii()
        );

        using var canvas        = new NKCharCanvas(8, 5);
        var       renderContext = new RenderContext(canvas);

        border.Render(renderContext, new Size2D(8, 5));

        // Inner region should not have RGB background
        for (var y = 1; y <= 3; y++)
        for (var x = 1; x <= 6; x++)
            Assert.False(canvas.Data[x, y].Style.BColor.IsRgb);
    }

    [Fact]
    public void Border_WithBackground_Borderless_FillsEntireRegion() {
        var border = new Border(
            new EmptyElement(),
            style: NKBorderStyle.Borderless,
            background: NKColor.FromRgb(0, 0, 255)
        );

        using var canvas        = new NKCharCanvas(6, 4);
        var       renderContext = new RenderContext(canvas);

        border.Render(renderContext, new Size2D(6, 4));

        for (var y = 0; y < 4; y++)
        for (var x = 0; x < 6; x++)
            Assert.Equal(NKColor.FromRgb(0, 0, 255), canvas.Data[x, y].Style.BColor);
    }

    [Fact]
    public void Border_WithPaddingAndBackground_FillsPaddingWithBackground() {
        var text = new Text(new AnsiString("X"));

        var border = new Border(
            text,
            new Spacing(Dimension.Chars(1)),
            style: NKBorderStyle.GetAscii(),
            background: NKColor.FromRgb(0, 255, 0)
        );

        // Size: Content 1x1 + Padding (2x2) = 3x3 inner + Border (2x2) = 5x5 total
        using var canvas        = new NKCharCanvas(5, 5);
        var       renderContext = new RenderContext(canvas);

        border.Render(renderContext, new Size2D(5, 5));

        // Border corners
        Assert.Equal('+', canvas.Data[0, 0].Char);
        Assert.Equal('+', canvas.Data[4, 0].Char);
        Assert.Equal('+', canvas.Data[0, 4].Char);
        Assert.Equal('+', canvas.Data[4, 4].Char);

        // Child 'X' is at (2, 2)
        Assert.Equal('X', canvas.Data[2, 2].Char);

        // Padding cells around 'X' must have the background color
        Assert.Equal(NKColor.FromRgb(0, 255, 0), canvas.Data[1, 1].Style.BColor);
        Assert.Equal(NKColor.FromRgb(0, 255, 0), canvas.Data[2, 1].Style.BColor);
        Assert.Equal(NKColor.FromRgb(0, 255, 0), canvas.Data[3, 1].Style.BColor);
        Assert.Equal(NKColor.FromRgb(0, 255, 0), canvas.Data[1, 2].Style.BColor);
        Assert.Equal(NKColor.FromRgb(0, 255, 0), canvas.Data[3, 2].Style.BColor);
        Assert.Equal(NKColor.FromRgb(0, 255, 0), canvas.Data[1, 3].Style.BColor);
        Assert.Equal(NKColor.FromRgb(0, 255, 0), canvas.Data[2, 3].Style.BColor);
        Assert.Equal(NKColor.FromRgb(0, 255, 0), canvas.Data[3, 3].Style.BColor);
    }

    [Fact]
    public void Border_WithReactiveSignalBackground_UpdatesOnSignalChange() {
        var signal = new Signal<NKColor?>(NKColor.FromRgb(255, 0, 0));

        var border = new Border(
            new Text(new AnsiString("OK")),
            new Spacing(Dimension.Chars(1)),
            style: NKBorderStyle.GetAscii(),
            background: signal
        );

        using var canvas1        = new NKCharCanvas(6, 4);
        var       renderContext1 = new RenderContext(canvas1);
        border.Render(renderContext1, new Size2D(6, 4));

        Assert.Equal(NKColor.FromRgb(255, 0, 0), canvas1.Data[1, 1].Style.BColor);

        // Change the signal
        signal.Value = NKColor.FromRgb(0, 0, 255);

        using var canvas2        = new NKCharCanvas(6, 4);
        var       renderContext2 = new RenderContext(canvas2);
        border.Render(renderContext2, new Size2D(6, 4));

        Assert.Equal(NKColor.FromRgb(0, 0, 255), canvas2.Data[1, 1].Style.BColor);
    }

    private sealed class EmptyElement : IElement {
        public Size2D Measure(LayoutContext context)                => Size2D.Zero;
        public void   Render(RenderContext  context, Size2D parent) { }
    }
}