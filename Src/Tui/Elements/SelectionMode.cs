// NeoKolors
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Defines the selection behavior mode for a <see cref="SelectionList{T}" /> or
///     <see cref="ItemSelection{T}" />.
/// </summary>
public enum SelectionMode {
    /// <summary>
    ///     At most one item can be selected at any given time (e.g. radio buttons or picker
    ///     lists).
    /// </summary>
    SINGLE,

    /// <summary>
    ///     Zero, one, or multiple items can be selected simultaneously (e.g. checkboxes or
    ///     multi-select lists).
    /// </summary>
    MULTIPLE
}