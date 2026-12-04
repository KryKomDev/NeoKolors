// NeoKolors
// Copyright (c) krystof 2026

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Specifies the positioning strategy for a <see cref="Popup" /> overlay relative to the
///     viewport or trigger element.
/// </summary>
public enum PopupPlacement {
    /// <summary>Centered horizontally and vertically within the canvas viewport.</summary>
    CENTER,

    /// <summary>Centered horizontally at the top edge of the canvas viewport.</summary>
    TOP_CENTER,

    /// <summary>Centered horizontally at the bottom edge of the canvas viewport.</summary>
    BOTTOM_CENTER,

    /// <summary>
    ///     Anchored relative to the trigger/child element's layout position with automatic
    ///     boundary flipping.
    /// </summary>
    ANCHOR,

    /// <summary>
    ///     Positioned at explicit canvas coordinates specified by
    ///     <see cref="Popup.Position" />.
    /// </summary>
    MANUAL
}