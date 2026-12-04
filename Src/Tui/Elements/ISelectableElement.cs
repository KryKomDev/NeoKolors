// NeoKolors
// Copyright (c) krystof 2026

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Represents an element that can be selected (chosen as value or toggled)
///     within a selection group or list.
///     Carries strictly state information and does not force any visual indicator glyphs or
///     padding.
/// </summary>
public interface ISelectableElement : IHighlightableElement {
    /// <summary>
    ///     Gets whether this element is currently selected.
    /// </summary>
    bool IsSelected { get; }

    /// <summary>
    ///     Updates the selection state of this element.
    /// </summary>
    /// <param name="selected"><c>true</c> if selected; otherwise, <c>false</c>.</param>
    void SetSelected(bool selected);
}