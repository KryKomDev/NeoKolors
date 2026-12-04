// NeoKolors
// Copyright (c) 2026 KryKom

using NeoKolors.Console;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Defines an interactive UI element that can receive input focus and process console
///     keyboard events.
/// </summary>
public interface IFocusableElement : IElement {
    /// <summary>
    ///     Gets whether this element currently has input focus.
    /// </summary>
    bool HasFocus { get; }

    /// <summary>
    ///     Gets whether this element is eligible to receive keyboard focus.
    ///     Default is <c>true</c>.
    /// </summary>
    bool IsFocusable => true;

    /// <summary>
    ///     Gets the tab navigation index of this element.
    ///     Elements with explicit TabIndex >= 0 are visited in ascending order.
    ///     Default is 0 (natural document order). Negative values exclude the element from tab
    ///     order.
    /// </summary>
    int TabIndex => 0;

    /// <summary>
    ///     Gets whether this element can currently receive focus (e.g. is focusable and enabled).
    /// </summary>
    bool CanReceiveFocus => IsFocusable;

    /// <summary>
    ///     Focuses this element to begin receiving keyboard input.
    /// </summary>
    void Focus();

    /// <summary>
    ///     Removes input focus from this element.
    /// </summary>
    void Blur();

    /// <summary>
    ///     Processes an incoming console key event.
    /// </summary>
    /// <param name="args">The console key event arguments.</param>
    /// <returns><c>true</c> if the key event was consumed; otherwise, <c>false</c>.</returns>
    bool HandleKey(KeyEventArgs args);
}