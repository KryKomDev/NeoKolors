// NeoKolors
// Copyright (c) krystof 2026

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Specifies the visibility and behavior of scrollbars in a <see cref="ScrollViewer" />.
/// </summary>
public enum ScrollBarVisibility : byte {
    /// <summary>Scrollbar appears automatically only when content exceeds the viewport.</summary>
    AUTO = 0,

    /// <summary>Scrollbar is permanently visible and reserves space in the layout.</summary>
    VISIBLE = 1,

    /// <summary>Scrollbar is hidden and does not reserve space, but scrolling is still permitted.</summary>
    HIDDEN = 2,

    /// <summary>
    ///     Scrolling is disabled along this axis; content is constrained to the available
    ///     viewport.
    /// </summary>
    DISABLED = 3
}