// NeoKolors
// Copyright (c) krystof 2026

using Metriks;
using NeoKolors.Common;

namespace NeoKolors.Tui.Core;

public interface ICharCanvas : ICharDrawer, IDisposable {

    /// <summary>
    ///     Gets the 2D grid of <see cref="NKCell" /> representing the contents of the character
    ///     canvas.
    /// </summary>
    /// <remarks>
    ///     This property provides access to the underlying data structure of the canvas, which
    ///     contains
    ///     individual cells responsible for rendering and styling characters. Each cell holds a
    ///     character
    ///     and its associated visual attributes. Modifications to this data will be reflected in
    ///     the
    ///     canvas rendering, allowing for dynamic updates and custom drawing operations.
    /// </remarks>
    public IReadOnlyList2D<NKCell> Data { get; }

    /// <summary>
    ///     Resizes the current canvas to the specified dimensions.
    /// </summary>
    /// <param name="size">The new dimensions to resize the canvas to.</param>
    public void Resize(Size2D size);

    /// <summary>
    ///     Resets the z-index of all elements within the current canvas to their default state,
    ///     removing any previously applied z-index transformations.
    /// </summary>
    public void ResetZ();

    /// <summary>
    ///     Applies a visual dimming or backdrop effect across the specified rectangular canvas
    ///     area.
    /// </summary>
    /// <param name="area">The rectangular bounds on the canvas to dim.</param>
    /// <param name="factor">
    ///     The luminance scaling factor between 0.0 (pitch black) and 1.0
    ///     (unchanged).
    /// </param>
    /// <param name="scrimColor">
    ///     Optional target tint color to blend towards. Defaults to deep
    ///     slate black.
    /// </param>
    /// <param name="effect">The style of backdrop effect to apply.</param>
    /// <param name="ditherChar">The fill character used for dither or solid effects.</param>
    /// <param name="dimPaletteAsRgb">
    ///     Whether to query and blend palette colors in full 24-bit
    ///     TrueColor RGB.
    /// </param>
    public void Dim(
        Rect2D              area,
        float               factor          = 0.35f,
        NKColor?            scrimColor      = null,
        PopupBackdropEffect effect          = PopupBackdropEffect.DIM,
        char                ditherChar      = '░',
        bool                dimPaletteAsRgb = true
    );

    /// <summary>
    ///     Draws the specified <see cref="AnsiString" /> on the canvas with optional ambient style
    ///     inheritance.
    /// </summary>
    public void Draw(AnsiString str, int xOffset, int yOffset, int z, NKStyle? ambientStyle) => Draw(str, xOffset, yOffset, z);

    /// <summary>
    ///     Draws a single <see cref="AnsiChar" /> onto the canvas with an optional OSC 8 hyperlink
    ///     URL.
    /// </summary>
    public void Draw(AnsiChar c, int xOffset, int yOffset, int z, string? linkUrl) => Draw(c, xOffset, yOffset, z);

    /// <summary>
    ///     Draws the specified <see cref="AnsiString" /> on the canvas with optional ambient style
    ///     and OSC 8 hyperlink URL propagation.
    /// </summary>
    public void Draw(AnsiString str, int xOffset, int yOffset, int z, NKStyle? ambientStyle, string? linkUrl) => Draw(linkUrl != null ? str.WithLink(linkUrl) : str, xOffset, yOffset, z, ambientStyle);

    /// <summary>
    ///     Draws a vertical line with an optional OSC 8 hyperlink URL.
    /// </summary>
    public void DrawVerticalLine(AnsiChar c, int x, int y, int length, int z, string? linkUrl) => DrawVerticalLine(c, x, y, length, z);

    /// <summary>
    ///     Draws a horizontal line with an optional OSC 8 hyperlink URL.
    /// </summary>
    public void DrawHorizontalLine(AnsiChar c, int x, int y, int length, int z, string? linkUrl) => DrawHorizontalLine(c, x, y, length, z);

    /// <summary>
    ///     Draws a rectangle with an optional OSC 8 hyperlink URL.
    /// </summary>
    public void DrawRect(AnsiChar c, int x, int y, int width, int height, int z, string? linkUrl) => DrawRect(c, x, y, width, height, z);
}