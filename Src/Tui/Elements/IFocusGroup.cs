// NeoKolors
// Copyright (c) krystof 2026

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Represents a composite focus container that manages keyboard focus and selection
///     traversal
///     among its child selectable elements.
/// </summary>
public interface IFocusGroup : IFocusableElement, IElementContainer {
    /// <summary>
    ///     Gets the collection of selectable / navigable child elements managed by this group.
    /// </summary>
    IReadOnlyList<IElement> SelectableItems { get; }

    /// <summary>
    ///     Gets or sets the index of the currently highlighted element, or -1 if none.
    /// </summary>
    int HighlightedIndex { get; set; }

    /// <summary>
    ///     Gets the currently highlighted element, or <c>null</c> if none.
    /// </summary>
    IElement? HighlightedElement { get; }

    /// <summary>
    ///     Whether children should be individually exposed in the global tab sequence.
    ///     Default is <c>false</c> (the group acts as a single composite tab stop).
    /// </summary>
    bool ExposeChildrenToTabSequence => false;

    /// <summary>
    ///     Navigates to the next selectable element in the specified direction.
    /// </summary>
    /// <param name="direction">The direction to move highlight.</param>
    /// <returns><c>true</c> if highlight moved; otherwise, <c>false</c>.</returns>
    bool MoveHighlight(FocusDirection direction);
}