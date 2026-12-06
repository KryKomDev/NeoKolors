// NeoKolors
// Copyright (c) krystof 2026

using System.Runtime.CompilerServices;
using Metriks;
using NeoKolors.Common;
using NeoKolors.Extensions;
using SkiaSharp;

namespace NeoKolors.Tui.Core;

public class NKCharCanvas : ICharCanvas {
    protected List2D<NKCell>    _data;
    protected List2D<int>       _zLay;
    protected List<NKImageData> _images;

    public IReadOnlyList2D<NKCell> Data => _data;

    public Size2D Size {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _data.Size;
    }

    public int Width {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _data.XSize;
    }

    public int Height {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _data.YSize;
    }

    public int XSize {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _data.XSize;
    }

    public int YSize {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _data.YSize;
    }

    public NKCharCanvas(Size2D size) : this(size.X, size.Y) { }

    public NKCharCanvas(int x, int y) {
        _data   = ListPool2D<NKCell>.Rent(x, y);
        _zLay   = ListPool2D<int>.Rent(x, y);
        _images = [];

        _data.Resize(x, y);
        _zLay.Resize(x, y);

        _data.Fill(NKCell.Default);
        _zLay.Fill(int.MinValue);
    }

    public NKCharCanvas(NKCharCanvas canvas) {
        _data   = ListPool2D<NKCell>.Rent(canvas.XSize, canvas.YSize);
        _zLay   = ListPool2D<int>.Rent(canvas.XSize, canvas.YSize);
        _images = [];

        _data.Resize(canvas.XSize, canvas.YSize);
        _zLay.Resize(canvas.XSize, canvas.YSize);

        _data.CopyFrom(canvas._data);
        _zLay.CopyFrom(canvas._zLay);
    }

    #region Drawing

    public void Draw(ICharCanvas canvas, int xOffset, int yOffset, int z) {
        if (xOffset                 >= XSize ||
            yOffset                 >= YSize ||
            xOffset + canvas.Size.X < 0      ||
            yOffset + canvas.Size.Y < 0
        )
            return;

        var xs = xOffset.BottomClamp(0);
        var ys = yOffset.BottomClamp(0);
        var xe = (xs + canvas.Size.X).TopClamp(XSize);
        var ye = (ys + canvas.Size.Y).TopClamp(YSize);

        // clear clusters

        if (xOffset > 0)
            for (var yi = ys; yi < ye; yi++)
                ClearClusterLeft(xOffset, yi);

        var r = xOffset + canvas.Size.X;

        if (r < XSize - 1)
            for (var yi = ys; yi < ye; yi++)
                ClearClusterRight(r, yi);

        // draw
        for (var x = xs; x < xe; x++)
        for (var y = ys; y < ye; y++) {
            if (_zLay[x, y] > z || canvas.Data[x - xOffset, y - yOffset].Flags.GetIsTransparent())
                continue;

            _data[x, y] = canvas.Data[x - xOffset, y - yOffset];
            _zLay[x, y] = z;
        }
    }

    public void Draw(AnsiChar c, int xOffset, int yOffset, int z) => Draw(c, xOffset, yOffset, z, null);

    public void Draw(AnsiChar c, int xOffset, int yOffset, int z, string? linkUrl) {
        if (xOffset < 0      ||
            yOffset < 0      ||
            xOffset >= XSize ||
            yOffset >= YSize ||
            z       < _zLay[xOffset, yOffset]
        )
            return;

        ClearCluster(xOffset, yOffset);

        var cell = new NKCell(c, NKCellFlags.SINGLE, linkUrl);
        _data[xOffset, yOffset] = cell with { Style = MergeCanvasStyle(_data[xOffset, yOffset].Style, cell.Style) };
        _zLay[xOffset, yOffset] = z;
    }

    public void Draw(AnsiString str, int xOffset, int yOffset, int z) => Draw(str, xOffset, yOffset, z, null, null);

    public void Draw(AnsiString str, int xOffset, int yOffset, int z, NKStyle? ambientStyle) => Draw(str, xOffset, yOffset, z, ambientStyle, null);

    public void Draw(AnsiString str, int xOffset, int yOffset, int z, NKStyle? ambientStyle, string? linkUrl) {
        if (AnsiString.IsNullOrEmpty(str) || yOffset >= YSize)
            return;

        var lines = str.Split('\n');

        if (yOffset + lines.Length < 0)
            return;

        var effectiveLink = linkUrl ?? str.LinkUrl;

        for (var y = yOffset.BottomClamp(0); y < (yOffset + lines.Length).TopClamp(YSize); y++) {
            var line = lines[y - yOffset];

            if (xOffset > 0 && xOffset < XSize)
                ClearClusterLeft(xOffset, y);

            if (xOffset + line.Length >= 0 && xOffset + line.Length < XSize)
                ClearClusterRight(xOffset + line.Length, y);

            var cells = NKCell.FromString(line);

            for (var x = xOffset.BottomClamp(0); x < (xOffset + cells.Length).TopClamp(XSize); x++) {
                if (_zLay[x, y] > z)
                    continue;

                var cell = cells[x - xOffset];

                var cellStyle = ambientStyle.HasValue
                    ? RenderContext.ApplyAmbientStyle(ambientStyle.Value, cell.Style)
                    : cell.Style;

                _data[x, y] = cell with {
                    Style = MergeCanvasStyle(_data[x, y].Style, cellStyle),
                    LinkUrl = effectiveLink ?? cell.LinkUrl
                };

                _zLay[x, y] = z;
            }
        }
    }

    public void Draw(
        SKImage           image,
        int               xOffset,
        int               yOffset,
        int               xSize,
        int               ySize,
        int               zLayer,
        SKSamplingOptions samplingOptions = default
    ) {
        _images.Add(
            new NKImageData {
                Image           = image,
                SamplingOptions = samplingOptions,
                ZLayer          = zLayer,
                Position        = new Point2D(xOffset, yOffset),
                Size            = new Size2D(xSize, ySize)
            }
        );

        for (var x = xOffset.BottomClamp(0); x < (xOffset + xSize).TopClamp(XSize); x++)
        for (var y = yOffset.BottomClamp(0); y < (yOffset + ySize).TopClamp(YSize); y++) {
            if (_zLay[x, y] > zLayer)
                continue;

            _zLay[x, y] = zLayer;
        }
    }

    public void DrawVerticalLine(AnsiChar c, int x, int y, int length, int z) => DrawVerticalLine(c, x, y, length, z, null);

    public void DrawVerticalLine(AnsiChar c, int x, int y, int length, int z, string? linkUrl) {
        if (x < 0 || x >= XSize || y < 0 || y >= YSize)
            return;

        for (var yi = y.BottomClamp(0); yi < (y + length).TopClamp(YSize); yi++) {
            if (_zLay[x, yi] > z)
                continue;

            var cell = new NKCell(c, NKCellFlags.SINGLE, linkUrl);
            _data[x, yi] = cell with { Style = MergeCanvasStyle(_data[x, yi].Style, cell.Style) };
            _zLay[x, yi] = z;
        }
    }

    public void DrawHorizontalLine(AnsiChar c, int x, int y, int length, int z) => DrawHorizontalLine(c, x, y, length, z, null);

    public void DrawHorizontalLine(AnsiChar c, int x, int y, int length, int z, string? linkUrl) {
        if (y < 0 || y >= YSize || x >= XSize || x + length < 0)
            return;

        if (x >= 0)
            ClearClusterLeft(x, y);

        if (x + length < XSize)
            ClearClusterRight(x + length, y);

        for (var xi = x.BottomClamp(0); xi < (x + length).TopClamp(XSize); xi++) {
            if (_zLay[xi, y] > z)
                continue;

            var cell = new NKCell(c, NKCellFlags.SINGLE, linkUrl);
            _data[xi, y] = cell with { Style = MergeCanvasStyle(_data[xi, y].Style, cell.Style) };
            _zLay[xi, y] = z;
        }
    }

    public void DrawRect(AnsiChar c, int x, int y, int width, int height, int z) => DrawRect(c, x, y, width, height, z, null);

    public void DrawRect(AnsiChar c, int x, int y, int width, int height, int z, string? linkUrl) {
        for (var yi = y.BottomClamp(0); yi < (y + height).TopClamp(YSize); yi++)
            DrawHorizontalLine(c, x, yi, width, z, linkUrl);
    }

    public void Dim(
        Rect2D              area,
        float               factor          = 0.35f,
        NKColor?            scrimColor      = null,
        PopupBackdropEffect effect          = PopupBackdropEffect.DIM,
        char                ditherChar      = '░',
        bool                dimPaletteAsRgb = true
    ) {
        if (effect == PopupBackdropEffect.NONE)
            return;

        var targetScrim = scrimColor ?? NKColor.FromRgb(10, 10, 16);
        var scrimR      = 10;
        var scrimG      = 10;
        var scrimB      = 16;

        if (targetScrim.IsRgb) {
            var raw = targetScrim.AsRgb;
            scrimR = (int)((raw >> 16) & 0xff);
            scrimG = (int)((raw >> 8)  & 0xff);
            scrimB = (int)(raw         & 0xff);
        }
        else if (targetScrim.IsPalette) {
            var (sr, sg, sb) = NKPaletteResolver.GetRgbComponents(targetScrim.AsPalette);
            scrimR           = sr;
            scrimG           = sg;
            scrimB           = sb;
            targetScrim      = NKColor.FromRgb((byte)scrimR, (byte)scrimG, (byte)scrimB);
        }

        var clampedFactor = Math.Clamp(factor, 0.0f, 1.0f);
        var xStart        = Math.Max(0, area.LowerX);
        var yStart        = Math.Max(0, area.LowerY);
        var xEnd          = Math.Min(XSize, area.HigherX);
        var yEnd          = Math.Min(YSize, area.HigherY);

        if (xStart >= xEnd || yStart >= yEnd)
            return;

        for (var y = yStart; y < yEnd; y++)
        for (var x = xStart; x < xEnd; x++) {
            var cell = _data[x, y];

            if (cell.Flags.GetIsTransparent())
                continue;

            switch (effect) {
                case PopupBackdropEffect.SOLID: _data[x, y] = new NKCell(ditherChar, new NKStyle(targetScrim, targetScrim)); break;

                case PopupBackdropEffect.FAINT: {
                    var style = cell.Style;
                    _data[x, y] = cell with { Style = style with { Styles = style.Styles | NKTextStyles.FAINT } };

                    break;
                }

                case PopupBackdropEffect.DITHER: {
                    if ((x + y) % 2 == 1 && ditherChar != ' ')
                        _data[x, y] = new NKCell(ditherChar, new NKStyle(targetScrim, targetScrim));
                    else
                        _data[x, y] = DimCell(cell, clampedFactor, scrimR, scrimG, scrimB, targetScrim, dimPaletteAsRgb);

                    break;
                }

                case PopupBackdropEffect.DIM:
                default:
                    _data[x, y] = DimCell(cell, clampedFactor, scrimR, scrimG, scrimB, targetScrim, dimPaletteAsRgb);

                    break;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static NKCell DimCell(
        NKCell  cell,
        float   factor,
        int     scrimR,
        int     scrimG,
        int     scrimB,
        NKColor targetScrim,
        bool    dimPaletteAsRgb
    ) {
        var style = cell.Style;

        // Dim Foreground
        var     fColor = style.FColor;
        NKColor newFColor;

        if (fColor.IsRgb) {
            var raw = fColor.AsRgb;
            var r   = (int)((raw >> 16) & 0xff);
            var g   = (int)((raw >> 8)  & 0xff);
            var b   = (int)(raw         & 0xff);

            var nr = (byte)Math.Clamp((int)(r * factor + scrimR * (1f - factor)), 0, 255);
            var ng = (byte)Math.Clamp((int)(g * factor + scrimG * (1f - factor)), 0, 255);
            var nb = (byte)Math.Clamp((int)(b * factor + scrimB * (1f - factor)), 0, 255);
            newFColor = NKColor.FromRgb(nr, ng, nb);
        }
        else if (fColor.IsPalette) {
            if (dimPaletteAsRgb) {
                var (r, g, b) = NKPaletteResolver.GetRgbComponents(fColor.AsPalette);
                var nr = (byte)Math.Clamp((int)(r * factor + scrimR * (1f - factor)), 0, 255);
                var ng = (byte)Math.Clamp((int)(g * factor + scrimG * (1f - factor)), 0, 255);
                var nb = (byte)Math.Clamp((int)(b * factor + scrimB * (1f - factor)), 0, 255);
                newFColor = NKColor.FromRgb(nr, ng, nb);
            }
            else {
                newFColor = DimPaletteColor(fColor.AsPalette);
            }
        }
        else {
            // Default text color
            var (r, g, b) = NKPaletteResolver.GetRgbComponents(NKConsoleColor.WHITE);
            var nr = (byte)Math.Clamp((int)(r * factor + scrimR * (1f - factor)), 0, 255);
            var ng = (byte)Math.Clamp((int)(g * factor + scrimG * (1f - factor)), 0, 255);
            var nb = (byte)Math.Clamp((int)(b * factor + scrimB * (1f - factor)), 0, 255);
            newFColor = NKColor.FromRgb(nr, ng, nb);
        }

        // Dim Background
        var     bColor = style.BColor;
        NKColor newBColor;

        if (bColor.IsRgb) {
            var raw = bColor.AsRgb;
            var r   = (int)((raw >> 16) & 0xff);
            var g   = (int)((raw >> 8)  & 0xff);
            var b   = (int)(raw         & 0xff);

            var nr = (byte)Math.Clamp((int)(r * factor + scrimR * (1f - factor)), 0, 255);
            var ng = (byte)Math.Clamp((int)(g * factor + scrimG * (1f - factor)), 0, 255);
            var nb = (byte)Math.Clamp((int)(b * factor + scrimB * (1f - factor)), 0, 255);
            newBColor = NKColor.FromRgb(nr, ng, nb);
        }
        else if (bColor.IsPalette) {
            if (dimPaletteAsRgb) {
                var (r, g, b) = NKPaletteResolver.GetRgbComponents(bColor.AsPalette);
                var nr = (byte)Math.Clamp((int)(r * factor + scrimR * (1f - factor)), 0, 255);
                var ng = (byte)Math.Clamp((int)(g * factor + scrimG * (1f - factor)), 0, 255);
                var nb = (byte)Math.Clamp((int)(b * factor + scrimB * (1f - factor)), 0, 255);
                newBColor = NKColor.FromRgb(nr, ng, nb);
            }
            else {
                newBColor = DimPaletteColor(bColor.AsPalette);
            }
        }
        else {
            newBColor = targetScrim;
        }

        return cell with {
            Style = style with {
                FColor = newFColor,
                BColor = newBColor,
                Styles = style.Styles | NKTextStyles.FAINT
            }
        };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static NKConsoleColor DimPaletteColor(NKConsoleColor color) =>
        color switch {
            NKConsoleColor.WHITE or NKConsoleColor.GRAY => NKConsoleColor.DARK_GRAY,
            NKConsoleColor.CYAN                         => NKConsoleColor.DARK_CYAN,
            NKConsoleColor.BLUE                         => NKConsoleColor.DARK_BLUE,
            NKConsoleColor.GREEN                        => NKConsoleColor.DARK_GREEN,
            NKConsoleColor.RED                          => NKConsoleColor.DARK_RED,
            NKConsoleColor.YELLOW                       => NKConsoleColor.DARK_YELLOW,
            NKConsoleColor.MAGENTA                      => NKConsoleColor.DARK_MAGENTA,
            _                                           => NKConsoleColor.BLACK
        };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static NKStyle MergeCanvasStyle(NKStyle canvasStyle, NKStyle incomingStyle) {
        var style = incomingStyle.BColor.IsDefault
            ? incomingStyle with { BColor = NKColor.Inherit }
            : incomingStyle;

        return canvasStyle.With(style);
    }

    #endregion

    #region Helper Methods

    private void ClearCluster(int x, int y) {
        if (!_data[x, y].Flags.GetIsCluster())
            return;

        for (var xi = x; xi >= 0; xi--) {
            _data[xi, y] = NKCell.Default with { Style = _data[xi, y].Style };

            if (_data[xi, y].Flags.GetIsClusterStart() ||
                (xi - 1 >= 0 && !_data[xi - 1, y].Flags.GetIsCluster())
            )
                break;
        }

        if (x + 1 < XSize && !_data[x + 1, y].Flags.GetIsClusterContinuation())
            return;

        for (var xi = x + 1; xi < XSize; xi++) {
            _data[xi, y] = NKCell.Default with { Style = _data[xi, y].Style };

            if (xi + 1 <= XSize                        ||
                !_data[xi + 1, y].Flags.GetIsCluster() ||
                _data[xi + 1, y].Flags.GetIsClusterStart()
            )
                break;
        }
    }

    private void ClearClusterLeft(int x, int y) {
        if (!_data[x, y].Flags.GetIsCluster())
            return;

        for (var xi = x; xi >= 0; xi--) {
            _data[xi, y] = NKCell.Default with { Style = _data[xi, y].Style };

            if (_data[xi, y].Flags.GetIsClusterStart() ||
                (xi - 1 >= 0 && !_data[xi - 1, y].Flags.GetIsCluster())
            )
                break;
        }
    }

    private void ClearClusterRight(int x, int y) {
        if (!_data[x, y].Flags.GetIsCluster())
            return;

        for (var xi = x; xi < XSize; xi++) {
            _data[xi, y] = NKCell.Default with { Style = _data[xi, y].Style };

            if (xi + 1 <= XSize                        ||
                !_data[xi + 1, y].Flags.GetIsCluster() ||
                _data[xi + 1, y].Flags.GetIsClusterStart()
            )
                break;
        }
    }

    #endregion

    public void Resize(Size2D size) {
        _data.Resize(size.X, size.Y);
        _zLay.Resize(size.X, size.Y);
    }

    public void ResetZ() {
        _zLay.Fill(int.MinValue);
    }

    public void Clean() {
        _data.Fill(NKCell.Default);
        _zLay.Fill(int.MinValue);
    }

    public void Dispose() {
        if (_data is null)
            return;

        _data.Clear();
        ListPool2D<NKCell>.Return(_data);
        _data = null!;

        _zLay.Clear();
        ListPool2D<int>.Return(_zLay);
        _zLay = null!;

        GC.SuppressFinalize(this);
    }
}