// NeoKolors
// Copyright (c) 2026 KryKom

using NeoKolors.Common;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Visual styling configuration for a <see cref="TreeView{T}" /> element.
/// </summary>
public record TreeViewStyle {
    /// <summary>Prefix icon rendered before expanded branch nodes.</summary>
    public string ExpandedIcon { get; init; } = "▼ ";

    /// <summary>Prefix icon rendered before collapsed branch nodes.</summary>
    public string CollapsedIcon { get; init; } = "▶ ";

    /// <summary>Prefix spacing/icon rendered before leaf nodes.</summary>
    public string LeafIcon { get; init; } = "  ";

    /// <summary>Optional type icon rendered after expand/collapse caret for branch nodes.</summary>
    public string BranchIcon { get; init; } = string.Empty;

    /// <summary>Optional type icon rendered before leaf item labels.</summary>
    public string ItemIcon { get; init; } = string.Empty;

    /// <summary>
    ///     Whether to render box-drawing tree guide connectors (<c>│</c>, <c>├─</c>,
    ///     <c>└─</c>).
    /// </summary>
    public bool ShowTreeLines { get; init; } = true;

    /// <summary>
    ///     Width in characters per tree indentation level when <see cref="ShowTreeLines" />
    ///     is false.
    /// </summary>
    public int IndentSize { get; init; } = 2;

    /// <summary>Style applied to idle rows.</summary>
    public NKStyle? NormalStyle { get; init; } = default;

    /// <summary>Style applied to the currently selected row when unfocused.</summary>
    public NKStyle? SelectedStyle { get; init; } = new(NKColor.White, NKColor.DarkGray, NKTextStyles.BOLD);

    /// <summary>Style applied to the hovered row.</summary>
    public NKStyle? HoverStyle { get; init; } = new(NKColor.White, NKColor.FromRgb(45, 45, 50));

    /// <summary>Style applied to the active keyboard cursor row or selected row when focused.</summary>
    public NKStyle? FocusedRowStyle { get; init; } = new(NKColor.White, NKColor.FromRgb(75, 75, 82), NKTextStyles.BOLD);

    /// <summary>Style applied to disabled rows.</summary>
    public NKStyle? DisabledStyle { get; init; } = new(NKColor.DarkGray);

    /// <summary>Style applied to tree guide lines.</summary>
    public NKStyle? GuideStyle { get; init; } = new(NKColor.DarkGray);

    /// <summary>Style applied to expand/collapse carets.</summary>
    public NKStyle? ExpandIconStyle { get; init; } = new(NKColor.Gray);

    /// <summary>Style applied to optional item badges.</summary>
    public NKStyle? BadgeStyle { get; init; } = new(NKColor.DarkGray);

    /// <summary>Optional border style enclosing the tree view. Default is null (borderless).</summary>
    public IBorderStyle? BorderStyle { get; init; } = default;

    /// <summary>Border style when unfocused.</summary>
    public NKStyle? BorderNormalStyle { get; init; } = new(NKColor.DarkGray);

    /// <summary>Border style when focused.</summary>
    public NKStyle? BorderFocusedStyle { get; init; } = new(NKColor.White);

    /// <summary>Style applied to scroll overflow indicators (<c>▲</c> and <c>▼</c>).</summary>
    public NKStyle? ScrollIndicatorStyle { get; init; } = new(NKColor.Gray);

    /// <summary>
    ///     Whether to render a vertical scrollbar on the right edge when content exceeds
    ///     viewport height.
    /// </summary>
    public bool ShowScrollBar { get; init; } = true;

    /// <summary>Character used for the vertical scrollbar track.</summary>
    public char ScrollBarTrackChar { get; init; } = '│';

    /// <summary>Character used for the vertical scrollbar thumb.</summary>
    public char ScrollBarThumbChar { get; init; } = '█';

    /// <summary>Style applied to vertical scrollbar track cells.</summary>
    public NKStyle? ScrollBarTrackStyle { get; init; } = new(NKColor.DarkGray);

    /// <summary>Style applied to vertical scrollbar thumb cells.</summary>
    public NKStyle? ScrollBarThumbStyle { get; init; } = new(NKColor.Gray);

    /// <summary>Inner padding between border and tree rows.</summary>
    public Spacing Padding { get; init; } = Spacing.Zero;

    /// <summary>Outer margin surrounding the tree view.</summary>
    public Spacing Margin { get; init; } = Spacing.Zero;

    /// <summary>Default style configuration.</summary>
    public static TreeViewStyle Default { get; } = new();

    /// <summary>Compact file-explorer preset style with box-drawing guides.</summary>
    public static TreeViewStyle FileTree { get; } = new() {
        ExpandedIcon  = "▼ ",
        CollapsedIcon = "▶ ",
        LeafIcon      = "  ",
        BranchIcon    = string.Empty,
        ItemIcon      = string.Empty,
        ShowTreeLines = true,
        IndentSize    = 2
    };
}