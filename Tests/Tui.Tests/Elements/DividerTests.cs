// NeoKolors.Test
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

using Common;
using Core;
using Metriks;

public class DividerTests {

    [Fact]
    public void VerticalDivider_DefaultMeasureAndRender_DrawsVerticalLineAcrossParentHeight() {
        var style   = new NKStyle(NKColor.DarkGray);
        var divider = new VerticalDivider(style);

        Assert.Equal(new Size2D(1, 1), divider.Measure(new LayoutContext(new Size2D(20, 10), new Size2D(20, 10))));

        using var canvas = new NKCharCanvas(4, 5);
        divider.Render(new RenderContext(canvas), new Size2D(4, 5));

        for (var y = 0; y < 5; y++) {
            Assert.Equal('│',   canvas.Data[0, y].Char);
            Assert.Equal(style, canvas.Data[0, y].Style);
            Assert.NotEqual('│', canvas.Data[1, y].Char);
        }
    }

    [Fact]
    public void HorizontalDivider_DefaultMeasureAndRender_DrawsHorizontalLineAcrossParentWidth() {
        var style   = new NKStyle(NKColor.Gray);
        var divider = new HorizontalDivider(style);

        Assert.Equal(new Size2D(1, 1), divider.Measure(new LayoutContext(new Size2D(20, 10), new Size2D(20, 10))));

        using var canvas = new NKCharCanvas(6, 3);
        divider.Render(new RenderContext(canvas), new Size2D(6, 3));

        for (var x = 0; x < 6; x++) {
            Assert.Equal('─',   canvas.Data[x, 0].Char);
            Assert.Equal(style, canvas.Data[x, 0].Style);
            Assert.NotEqual('─', canvas.Data[x, 1].Char);
        }
    }

    [Fact]
    public void VerticalDivider_CustomCharLengthMargin_RespectsMeasureAndRender() {
        var divider = new VerticalDivider(
            character: '║',
            length: 3,
            margin: new Spacing(1, 1, 2, 1)
        );

        Assert.Equal(new Size2D(4, 5), divider.Measure(new LayoutContext(new Size2D(20, 20), new Size2D(20, 20))));

        using var canvas = new NKCharCanvas(6, 6);
        divider.Render(new RenderContext(canvas), new Size2D(6, 6));

        Assert.NotEqual('║', canvas.Data[2, 0].Char);
        Assert.Equal('║', canvas.Data[2, 1].Char);
        Assert.Equal('║', canvas.Data[2, 2].Char);
        Assert.Equal('║', canvas.Data[2, 3].Char);
        Assert.NotEqual('║', canvas.Data[2, 4].Char);
    }

    [Fact]
    public void HorizontalDivider_CustomCharLengthMargin_RespectsMeasureAndRender() {
        var divider = new HorizontalDivider {
            Char   = '═',
            Length = 4,
            Margin = new Spacing(1, 0, 2, 1)
        };

        Assert.Equal(new Size2D(7, 2), divider.Measure(new LayoutContext(new Size2D(20, 20), new Size2D(20, 20))));

        using var canvas = new NKCharCanvas(10, 3);
        divider.Render(new RenderContext(canvas), new Size2D(10, 3));

        Assert.NotEqual('═', canvas.Data[1, 1].Char);
        Assert.Equal('═', canvas.Data[2, 1].Char);
        Assert.Equal('═', canvas.Data[3, 1].Char);
        Assert.Equal('═', canvas.Data[4, 1].Char);
        Assert.Equal('═', canvas.Data[5, 1].Char);
        Assert.NotEqual('═', canvas.Data[6, 1].Char);
    }

    [Fact]
    public void Dividers_InStretchedFlex_SpanFullSiblingCrossAxis() {
        var row = new Flex(
            direction: FlexDirection.ROW,
            alignItems: FlexAlign.STRETCH,
            children: new IElement[] {
                new Text(new AnsiString("AB")),
                new VerticalDivider(),
                new Flex(
                    direction: FlexDirection.COLUMN,
                    alignItems: FlexAlign.STRETCH,
                    children: new IElement[] {
                        new Text(new AnsiString("Top")),
                        new HorizontalDivider(),
                        new Text(new AnsiString("Bottom"))
                    }
                )
            }
        );

        using var canvas = new NKCharCanvas(12, 4);
        row.Render(new RenderContext(canvas), new Size2D(12, 4));

        // VerticalDivider stretches to height 3 (rows 0..2 from Top + divider + Bottom column)
        Assert.Equal('│', canvas.Data[2, 0].Char);
        Assert.Equal('│', canvas.Data[2, 1].Char);
        Assert.Equal('│', canvas.Data[2, 2].Char);

        // HorizontalDivider stretches to width 6 ("Bottom") on row 1 of right column (cols 3..8)
        for (var x = 3; x < 9; x++)
            Assert.Equal('─', canvas.Data[x, 1].Char);
    }

    [Fact]
    public void Dividers_ReactiveSignalsAndSizing_UpdateOutput() {
        var ch    = new Signal<char>('-');
        var style = new Signal<NKStyle>(new NKStyle(NKColor.Gray));

        var hDiv = new HorizontalDivider(
            style,
            ch,
            sizing: Sizing.FromWidth(Dimension.Chars(4))
        );

        Assert.Equal(new Size2D(4, 1), hDiv.Measure(new LayoutContext(new Size2D(20, 10), new Size2D(20, 10))));

        using var canvas = new NKCharCanvas(10, 2);
        hDiv.Render(new RenderContext(canvas), new Size2D(10, 2));

        for (var x = 0; x < 4; x++)
            Assert.Equal('-', canvas.Data[x, 0].Char);

        Assert.NotEqual('-', canvas.Data[4, 0].Char);

        ch.Value    = '━';
        style.Value = new NKStyle(NKColor.Cyan);

        using var canvas2 = new NKCharCanvas(10, 2);
        hDiv.Render(new RenderContext(canvas2), new Size2D(10, 2));

        for (var x = 0; x < 4; x++) {
            Assert.Equal('━',         canvas2.Data[x, 0].Char);
            Assert.Equal(style.Value, canvas2.Data[x, 0].Style);
        }
    }

    [Fact]
    public void Dividers_DegenerateBounds_DoNotThrowOrDrawOutOfBounds() {
        var vDiv = new VerticalDivider(margin: new Spacing(1));
        var hDiv = new HorizontalDivider(length: 0);

        using var canvas = new NKCharCanvas(4, 4);
        vDiv.Render(new RenderContext(canvas), new Size2D(1, 1));
        hDiv.Render(new RenderContext(canvas), new Size2D(4, 4));
        vDiv.Render(new RenderContext(canvas), Size2D.Zero);

        for (var y = 0; y < 4; y++)
        for (var x = 0; x < 4; x++) {
            Assert.NotEqual('│', canvas.Data[x, y].Char);
            Assert.NotEqual('─', canvas.Data[x, y].Char);
        }
    }
}