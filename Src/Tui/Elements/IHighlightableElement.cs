// NeoKolors
// Copyright (c) krystof 2026

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Represents an element that can receive highlight state notifications
///     (e.g. when hovered by mouse or navigated to by a focus or selection group).
///     Carries strictly state information and does not force any visual indicator glyphs or
///     padding.
/// </summary>
public interface IHighlightableElement : IElement {
    /// <summary>
    ///     Gets whether this element is currently highlighted.
    /// </summary>
    bool IsHighlighted { get; }

    /// <summary>
    ///     Updates the highlight state of this element.
    /// </summary>
    /// <param name="highlighted"><c>true</c> if highlighted; otherwise, <c>false</c>.</param>
    void SetHighlighted(bool highlighted);
}