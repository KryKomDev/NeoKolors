// NeoKolors
// Copyright (c) 2026 KryKom

using System.Diagnostics.CodeAnalysis;
using NeoKolors.Common;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Represents a node inside a <see cref="TreeView{T}" /> hierarchy.
/// </summary>
/// <typeparam name="T">The underlying data type associated with each tree node.</typeparam>
public class TreeViewItem<T> {
    private readonly bool? _isBranch;

    /// <summary>Gets the underlying value associated with this tree node.</summary>
    public required T Value { get; init; }

    /// <summary>Gets the display label rendered for this node.</summary>
    public AnsiString Label { get; init; } = AnsiString.Empty;

    /// <summary>Optional trailing badge rendered next to the label (e.g. count or status tag).</summary>
    public AnsiString? Badge { get; init; }

    /// <summary>Gets the child nodes belonging to this node.</summary>
    public IReadOnlyList<TreeViewItem<T>> Children { get; init; } = [];

    /// <summary>Gets or sets whether this node behaves as an expandable branch (even when empty).</summary>
    public bool IsBranch {
        get => _isBranch ?? Children.Count > 0;
        init => _isBranch = value;
    }

    /// <summary>Gets or sets whether this branch node is expanded.</summary>
    public bool IsExpanded { get; set; }

    /// <summary>Gets or sets whether this node is enabled for interaction.</summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>Gets whether this node contains child items.</summary>
    public bool HasChildren => Children.Count > 0;

    public TreeViewItem() { }

    [SetsRequiredMembers]
    public TreeViewItem(
        T                               value,
        AnsiString?                     label      = null,
        IReadOnlyList<TreeViewItem<T>>? children   = null,
        bool?                           isBranch   = null,
        bool                            isExpanded = false,
        AnsiString?                     badge      = null,
        bool                            isEnabled  = true
    ) {
        Value      = value;
        Label      = label    ?? new AnsiString(value?.ToString() ?? string.Empty);
        Children   = children ?? [];
        _isBranch  = isBranch;
        IsExpanded = isExpanded;
        Badge      = badge;
        IsEnabled  = isEnabled;
    }
}