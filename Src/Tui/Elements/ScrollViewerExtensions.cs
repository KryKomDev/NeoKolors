// NeoKolors
// Copyright (c) krystof 2026

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Extension methods for fluently creating and configuring <see cref="ScrollViewer" />
///     containers.
/// </summary>
public static class ScrollViewerExtensions {
    /// <summary>
    ///     Wraps the current element inside a <see cref="ScrollViewer" /> with the specified
    ///     configuration.
    /// </summary>
    /// <param name="element">The child element to host inside the scroll viewer.</param>
    /// <param name="vertical">Vertical scrollbar visibility and behavior.</param>
    /// <param name="horizontal">Horizontal scrollbar visibility and behavior.</param>
    /// <param name="wheelDelta">Number of lines/columns to scroll per wheel notch.</param>
    /// <returns>A new <see cref="ScrollViewer" /> instance hosting the element.</returns>
    public static ScrollViewer AsScrollable(
        this IElement       element,
        ScrollBarVisibility vertical   = ScrollBarVisibility.AUTO,
        ScrollBarVisibility horizontal = ScrollBarVisibility.DISABLED,
        int                 wheelDelta = 3
    ) =>
        new(element) {
            VerticalScrollBarVisibility   = vertical,
            HorizontalScrollBarVisibility = horizontal,
            WheelDelta                    = wheelDelta
        };
}