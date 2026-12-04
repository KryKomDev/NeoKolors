// NeoKolors
// Copyright (c) krystof 2026

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Specifies which keyboard keys navigate between selectable elements within a
///     focus/selection group.
/// </summary>
public enum GroupNavigationKeys {
    /// <summary>
    ///     Directional arrow keys (Up/Down or Left/Right) navigate items within the group;
    ///     Tab exits the group to the next outer focusable element.
    /// </summary>
    ARROWS,

    /// <summary>
    ///     Directional arrow keys navigate items within the group, and Tab also steps between
    ///     items
    ///     until the boundary is reached, at which point Tab exits the group.
    /// </summary>
    ARROWS_AND_TAB,

    /// <summary>
    ///     Only Tab / Shift+Tab navigate items within the group until the boundary is reached.
    /// </summary>
    TAB
}