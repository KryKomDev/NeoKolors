// NeoKolors
// Copyright (c) 2026 KryKom

using NeoKolors.Common;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Encapsulates the visual styling and layout configuration for a numeric input or stepper
///     control.
/// </summary>
public record NumberInputStyle {
    public TextInputStyle InputStyle          { get; init; } = TextInputStyle.Default;
    public NumberSpinMode SpinButtons         { get; init; } = NumberSpinMode.SPLIT;
    public string         DecrementText       { get; init; } = " - ";
    public string         IncrementText       { get; init; } = " + ";
    public NKStyle        ButtonNormalStyle   { get; init; } = new(NKColor.Cyan, styles: NKTextStyles.BOLD);
    public NKStyle        ButtonHoverStyle    { get; init; } = new(NKColor.Black, NKColor.Cyan, NKTextStyles.BOLD);
    public NKStyle        ButtonPressedStyle  { get; init; } = new(NKColor.Black, NKColor.White, NKTextStyles.BOLD);
    public NKStyle        ButtonDisabledStyle { get; init; } = new(NKColor.DarkGray);
    public Spacing        ButtonPadding       { get; init; } = Spacing.Zero;
    public int            Gap                 { get; init; } = 1;

    /// <summary>Default stepper style with [ - ] and [ + ] buttons.</summary>
    public static NumberInputStyle Default { get; } = new();

    /// <summary>Split stepper style: [ - ]  value  [ + ].</summary>
    public static NumberInputStyle Split { get; } = new() { SpinButtons = NumberSpinMode.SPLIT };

    /// <summary>Compact inline arrows: [ value ▲▼ ].</summary>
    public static NumberInputStyle InlineArrows { get; } = new() {
        SpinButtons   = NumberSpinMode.INLINE,
        DecrementText = "▼",
        IncrementText = "▲",
        Gap           = 0
    };

    /// <summary>Borderless input box with split buttons.</summary>
    public static NumberInputStyle Borderless { get; } = new() {
        InputStyle = TextInputStyle.Borderless
    };

    /// <summary>Minimalist text box with no stepper buttons.</summary>
    public static NumberInputStyle NoButtons { get; } = new() {
        SpinButtons = NumberSpinMode.NONE
    };

    /// <summary>Minimalist ASCII style.</summary>
    public static NumberInputStyle Minimal { get; } = new() {
        InputStyle    = TextInputStyle.Borderless,
        DecrementText = "-",
        IncrementText = "+",
        Gap           = 1
    };
}