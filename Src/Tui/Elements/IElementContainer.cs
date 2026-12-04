// NeoKolors
// Copyright (c) krystof 2026

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Defines an element that hosts one or more child elements in the visual or logical tree.
/// </summary>
public interface IElementContainer : IElement {

    /// <summary>
    ///     Gets the immediate child elements hosted by this container.
    /// </summary>
    IEnumerable<IElement> GetChildren();
}