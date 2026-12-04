// NeoKolors
// Copyright (c) krystof 2026

using Metriks;
using NeoKolors.Common;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Base class for single-cell vertical and horizontal divider line elements.
/// </summary>
public abstract class ADivider : IElement {

    /// <summary>
    ///     Gets or sets the visual style applied to the divider character.
    /// </summary>
    public Bindable<NKStyle> Style { get; init; } = default;

    /// <summary>
    ///     Gets or sets the character drawn along the divider line.
    /// </summary>
    public Bindable<char> Char { get; init; }

    /// <summary>
    ///     Gets or sets an optional explicit length in character cells along the divider axis.
    ///     When <see langword="null" />, the divider spans the available parent space along its
    ///     axis
    ///     during rendering and measures as 1 cell along its axis unless constrained by
    ///     <see cref="Sizing" />.
    /// </summary>
    public Bindable<int?> Length { get; init; } = default;

    /// <summary>
    ///     Gets or sets the margin surrounding the divider.
    /// </summary>
    public Bindable<Spacing> Margin { get; init; } = default;

    /// <summary>
    ///     Gets or sets optional sizing constraints applied to the divider.
    /// </summary>
    public Bindable<Sizing> Sizing { get; init; } = default;

    /// <summary>
    ///     Gets or sets the relative or absolute z-index for rendering.
    /// </summary>
    public Bindable<ZIndex?> ZIndex { get; init; } = default;

    /// <summary>
    ///     Gets the default box-drawing character used when <see cref="Char" /> is not overridden.
    /// </summary>
    protected abstract char DefaultChar { get; }

    /// <summary>
    ///     Gets whether this divider runs vertically along the Y axis (<see langword="true" />)
    ///     or horizontally along the X axis (<see langword="false" />).
    /// </summary>
    protected abstract bool IsVertical { get; }

    /// <summary>
    ///     Initializes a new divider element.
    /// </summary>
    protected ADivider(
        Bindable<NKStyle> style     = default,
        Bindable<char>    character = default,
        Bindable<int?>    length    = default,
        Bindable<Spacing> margin    = default,
        Bindable<Sizing>  sizing    = default,
        Bindable<ZIndex?> zIndex    = default
    ) {
        Style  = style;
        Char   = character;
        Length = length;
        Margin = margin;
        Sizing = sizing;
        ZIndex = zIndex;
    }

    /// <inheritdoc />
    public Size2D Measure(LayoutContext context) {
        var margin         = Margin.AsT.Resolve(context, true);
        var explicitLength = Length.AsT;
        var axisSize       = explicitLength.HasValue ? Math.Max(0, explicitLength.Value) : 1;

        var contentSize = IsVertical
            ? new Size2D(1        + margin.Horizontal, axisSize + margin.Vertical)
            : new Size2D(axisSize + margin.Horizontal, 1        + margin.Vertical);

        var sizing = Sizing.AsT;

        return sizing != default ? sizing.ToSize(context, contentSize, true) : contentSize;
    }

    /// <inheritdoc />
    public void Render(RenderContext context, Size2D parent) {
        var layoutContext = new LayoutContext(parent, context.Size);
        var actualParent  = parent;
        var sizing        = Sizing.AsT;

        if (sizing != default)
            actualParent = sizing.ToSize(layoutContext, parent, false);

        var margin      = Margin.AsT.Resolve(layoutContext);
        var innerWidth  = Math.Max(0, actualParent.X - margin.Horizontal);
        var innerHeight = Math.Max(0, actualParent.Y - margin.Vertical);

        if (innerWidth <= 0 || innerHeight <= 0)
            return;

        var maxLength      = IsVertical ? innerHeight : innerWidth;
        var explicitLength = Length.AsT;

        var drawLength = explicitLength.HasValue
            ? Math.Clamp(explicitLength.Value, 0, maxLength)
            : maxLength;

        if (drawLength <= 0)
            return;

        var glyph = Char.AsT;

        if (glyph == '\0')
            glyph = DefaultChar;

        var divider   = new AnsiChar(glyph, Style.AsT);
        var zIndex    = ZIndex.AsT?.GetValue(context.ZIndex) ?? context.ZIndex;
        var relativeZ = zIndex - context.ZIndex;

        if (IsVertical)
            context.DrawVerticalLine(divider, margin.Left, margin.Top, drawLength, relativeZ);
        else
            context.DrawHorizontalLine(divider, margin.Left, margin.Top, drawLength, relativeZ);
    }
}