// NeoKolors
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Core;

/// <summary>
///     Defines the visual effect applied to the underlying background canvas when a popup
///     overlay is active.
/// </summary>
public enum PopupBackdropEffect {
    /// <summary>
    ///     Darkens underlying foreground and background colors by blending them towards the scrim
    ///     color
    ///     and applying the ANSI faint style attribute, while preserving all existing characters
    ///     and layout.
    /// </summary>
    DIM,

    /// <summary>
    ///     Applies the ANSI faint / decreased intensity style attribute to all underlying text
    ///     cells,
    ///     keeping original color types intact while lowering brightness natively.
    /// </summary>
    FAINT,

    /// <summary>
    ///     Applies a classic terminal half-tone checkerboard / dither pattern across the
    ///     background.
    /// </summary>
    DITHER,

    /// <summary>
    ///     Overwrites all background cells with the scrim character and scrim color (legacy solid
    ///     backdrop).
    /// </summary>
    SOLID,

    /// <summary>
    ///     No visual modification to the background; underlying elements retain normal appearance.
    /// </summary>
    NONE
}