// NeoKolors
// Copyright (c) 2026 KryKom

using NeoKolors.Common;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Encapsulates the visual styling and decorative layout configuration for a text input
///     element.
/// </summary>
public record TextInputStyle {
    public NKStyle       NormalStyle      { get; init; } = NKStyle.Inherit;
    public NKStyle?      FocusedStyle     { get; init; } = default;
    public NKStyle?      DisabledStyle    { get; init; } = new NKStyle(NKColor.DarkGray);
    public NKStyle?      PlaceholderStyle { get; init; } = new NKStyle(NKColor.DarkGray);
    public NKStyle?      CursorStyle      { get; init; } = default;
    public char          CursorChar       { get; init; } = ' ';
    public TimeSpan      CursorBlinkRate  { get; init; } = TimeSpan.FromMilliseconds(530);
    public IBorderStyle? BorderStyle      { get; init; } = NKBorderStyle.GetNormal();
    public Spacing       Padding          { get; init; } = new(0, 1);
    public NKColor?      Background       { get; init; } = default;

    /// <summary>Default rounded border style with standard colors.</summary>
    public static TextInputStyle Default { get; } = new();

    /// <summary>Borderless style with no outer frame.</summary>
    public static TextInputStyle Borderless { get; } = new() { BorderStyle = NKBorderStyle.Borderless };

    /// <summary>Underlined style with cyan text and underline on focus.</summary>
    public static TextInputStyle Underlined { get; } = new() {
        BorderStyle  = NKBorderStyle.Borderless,
        FocusedStyle = new NKStyle(NKColor.Cyan, styles: NKTextStyles.UNDERLINE)
    };
}