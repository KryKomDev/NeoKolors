// NeoKolors
// Copyright (c) krystof 2026

using NeoKolors.Common;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     A 1-column vertical divider element that draws a vertical line across its allocated
///     height.
/// </summary>
public class VerticalDivider : ADivider {

    /// <inheritdoc />
    protected override char DefaultChar => '│';

    /// <inheritdoc />
    protected override bool IsVertical => true;

    /// <summary>
    ///     Initializes a new <see cref="VerticalDivider" /> element.
    /// </summary>
    /// <param name="style">Optional style applied to the divider character.</param>
    /// <param name="character">Character used to draw the line. Defaults to <c>'│'</c>.</param>
    /// <param name="length">Optional explicit height in character cells.</param>
    /// <param name="margin">Optional margin surrounding the divider.</param>
    /// <param name="sizing">Optional sizing constraints applied to the divider.</param>
    /// <param name="zIndex">Optional z-index override for rendering.</param>
    public VerticalDivider(
        Bindable<NKStyle> style     = default,
        Bindable<char>    character = default,
        Bindable<int?>    length    = default,
        Bindable<Spacing> margin    = default,
        Bindable<Sizing>  sizing    = default,
        Bindable<ZIndex?> zIndex    = default
    ) : base(style, character.Value is not null ? character : '│', length, margin, sizing, zIndex) { }
}