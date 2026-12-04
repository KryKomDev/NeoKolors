// NeoKolors
// Copyright (c) krystof 2026

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Specifies how focus navigation behaves when reaching the boundaries of a container or
///     scope.
/// </summary>
public enum FocusNavigationMode {
    /// <summary>Wrap around from end to beginning and vice-versa.</summary>
    CYCLE,

    /// <summary>Stop at boundaries without wrapping or leaving the current scope.</summary>
    CONTAINED,

    /// <summary>Pass through boundaries and yield focus to the parent scope or outer tree.</summary>
    PASSTHROUGH
}