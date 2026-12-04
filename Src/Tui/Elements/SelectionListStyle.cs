// NeoKolors
// Copyright (c) 2026 KryKom

using NeoKolors.Common;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Encapsulates the complete visual styling configuration for a
///     <see cref="SelectionList{T}" /> or <see cref="ItemSelection{T}" />.
/// </summary>
public record SelectionListStyle {

    /// <summary>Style applied to unselected, idle items.</summary>
    public NKStyle? ItemNormalStyle { get; init; } = default;

    /// <summary>Style applied to selected items.</summary>
    public NKStyle? ItemSelectedStyle { get; init; } = new(NKColor.Cyan, styles: NKTextStyles.BOLD);

    /// <summary>Style applied when an item is hovered by the mouse pointer.</summary>
    public NKStyle? ItemHoverStyle { get; init; } = new(NKColor.White, NKColor.FromRgb(45, 45, 55));

    /// <summary>Style applied to the currently focused/active item row (keyboard cursor).</summary>
    public NKStyle? ItemActiveStyle { get; init; } = new(NKColor.White, NKColor.FromRgb(55, 55, 75));

    /// <summary>Style applied when an item is both selected AND actively focused/hovered.</summary>
    public NKStyle? ItemSelectedActiveStyle { get; init; } = new(NKColor.Cyan, NKColor.FromRgb(55, 55, 75), NKTextStyles.BOLD);

    /// <summary>Style applied to disabled items.</summary>
    public NKStyle? ItemDisabledStyle { get; init; } = new(NKColor.DarkGray);

    /// <summary>Style applied to the selection indicator when an item is selected.</summary>
    public NKStyle? SelectedIndicatorStyle { get; init; } = new(NKColor.Cyan);

    /// <summary>Style applied to the selection indicator when an item is unselected.</summary>
    public NKStyle? UnselectedIndicatorStyle { get; init; } = new(NKColor.DarkGray);

    /// <summary>Style applied to the active cursor indicator (e.g. <c>&gt;</c>).</summary>
    public NKStyle? CursorStyle { get; init; } = new(NKColor.Yellow, styles: NKTextStyles.BOLD);

    /// <summary>Style applied to item secondary descriptions.</summary>
    public NKStyle? DescriptionStyle { get; init; } = new(NKColor.Gray, styles: NKTextStyles.ITALIC);

    /// <summary>Glyph string prepended to selected items. Default is <c>"● "</c>.</summary>
    public string? SelectedIndicator { get; init; } = "● ";

    /// <summary>Glyph string prepended to unselected items. Default is <c>"○ "</c>.</summary>
    public string? UnselectedIndicator { get; init; } = "○ ";

    /// <summary>Optional cursor glyph prepended to the active row. Set to <c>null</c> to omit.</summary>
    public string? CursorIndicator { get; init; } = "> ";

    /// <summary>
    ///     Border style enclosing the selection list element. Default is <c>null</c>
    ///     (borderless).
    /// </summary>
    public IBorderStyle? BorderStyle { get; init; } = default;

    /// <summary>Style applied to the border when the element is idle/unfocused.</summary>
    public NKStyle? BorderNormalStyle { get; init; } = new(NKColor.DarkGray);

    /// <summary>Style applied to the border when the element has keyboard focus.</summary>
    public NKStyle? BorderFocusedStyle { get; init; } = new(NKColor.Cyan);

    /// <summary>Style applied to scroll overflow indicators (<c>▲</c> and <c>▼</c>).</summary>
    public NKStyle? ScrollIndicatorStyle { get; init; } = new(NKColor.Yellow);

    /// <summary>Inner padding between the border and item content.</summary>
    public Spacing Padding { get; init; } = Spacing.Zero;

    /// <summary>Outer margin surrounding the selection list.</summary>
    public Spacing Margin { get; init; } = Spacing.Zero;

    /// <summary>Spacing in character cells between adjacent items.</summary>
    public int ItemGap { get; init; } = 0;

    /// <summary>Default visual style for selection lists.</summary>
    public static SelectionListStyle Default { get; } = new();

    /// <summary>Pre-configured style for radio button selections using <c>●</c> and <c>○</c>.</summary>
    public static SelectionListStyle Radio { get; } = new() {
        SelectedIndicator        = "● ",
        UnselectedIndicator      = "○ ",
        CursorIndicator          = "> ",
        SelectedIndicatorStyle   = new NKStyle(NKColor.Cyan),
        UnselectedIndicatorStyle = new NKStyle(NKColor.DarkGray)
    };

    /// <summary>Pre-configured style for checkbox selections using <c>[✓]</c> and <c>[ ]</c>.</summary>
    public static SelectionListStyle Checkbox { get; } = new() {
        SelectedIndicator        = "[✓] ",
        UnselectedIndicator      = "[ ] ",
        CursorIndicator          = "> ",
        SelectedIndicatorStyle   = new NKStyle(NKColor.Green, styles: NKTextStyles.BOLD),
        UnselectedIndicatorStyle = new NKStyle(NKColor.DarkGray),
        ItemSelectedStyle        = new NKStyle(NKColor.Green, styles: NKTextStyles.BOLD),
        ItemSelectedActiveStyle  = new NKStyle(NKColor.Green, NKColor.FromRgb(55, 55, 75), NKTextStyles.BOLD)
    };

    /// <summary>
    ///     Pre-configured classic style using ASCII <c>(•)</c> / <c>( )</c> and <c>[x]</c> /
    ///     <c>[ ]</c>.
    /// </summary>
    public static SelectionListStyle Classic { get; } = new() {
        SelectedIndicator        = "(•) ",
        UnselectedIndicator      = "( ) ",
        CursorIndicator          = "-> ",
        SelectedIndicatorStyle   = new NKStyle(NKColor.Cyan),
        UnselectedIndicatorStyle = new NKStyle(NKColor.DarkGray)
    };

    /// <summary>
    ///     Minimal style with no prefix indicators, relying purely on text styling and cursor
    ///     highlight.
    /// </summary>
    public static SelectionListStyle Minimal { get; } = new() {
        SelectedIndicator   = null,
        UnselectedIndicator = null,
        CursorIndicator     = "> ",
        ItemSelectedStyle   = new NKStyle(NKColor.Cyan, styles: NKTextStyles.BOLD | NKTextStyles.UNDERLINE)
    };

    /// <summary>Borderless style designed for flush embedding in cards and tables.</summary>
    public static SelectionListStyle Borderless { get; } = new() {
        BorderStyle = null,
        Padding     = Spacing.Zero,
        Margin      = Spacing.Zero
    };

    /// <summary>Card style enclosing items in a rounded border with inner padding.</summary>
    public static SelectionListStyle Card { get; } = new() {
        BorderStyle        = NKBorderStyle.GetNormal(),
        Padding            = new Spacing(Dimension.Chars(1), Dimension.Chars(1)),
        BorderNormalStyle  = new NKStyle(NKColor.DarkGray),
        BorderFocusedStyle = new NKStyle(NKColor.Cyan)
    };
}