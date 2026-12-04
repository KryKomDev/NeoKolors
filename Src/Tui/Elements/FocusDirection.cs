// NeoKolors
// Copyright (c) krystof 2026

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Specifies the direction for focus movement across focusable elements.
/// </summary>
public enum FocusDirection {
    /// <summary>Advance to the next element in tab sequence (Tab).</summary>
    NEXT,

    /// <summary>Retreat to the previous element in tab sequence (Shift+Tab).</summary>
    PREVIOUS,

    /// <summary>Navigate upwards to an adjacent element (Up Arrow).</summary>
    UP,

    /// <summary>Navigate downwards to an adjacent element (Down Arrow).</summary>
    DOWN,

    /// <summary>Navigate leftwards to an adjacent element (Left Arrow).</summary>
    LEFT,

    /// <summary>Navigate rightwards to an adjacent element (Right Arrow).</summary>
    RIGHT,

    /// <summary>Focus the very first focusable element in the current scope.</summary>
    FIRST,

    /// <summary>Focus the very last focusable element in the current scope.</summary>
    LAST
}