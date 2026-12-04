// NeoKolors
// Copyright (c) krystof 2026

using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     A container element that provides scrollable viewing of child content with viewport
///     clipping,
///     customizable scrollbars, mouse wheel navigation, and hit target coordinate scoping.
/// </summary>
public class ScrollViewer : IElementContainer {
    /// <summary>The scrollable child element.</summary>
    public Bindable<IElement?> Element { get; init; }

    /// <inheritdoc />
    public IEnumerable<IElement> GetChildren() {
        var el = Element.AsT;

        if (el != null)
            yield return el;
    }

    /// <summary>Controls visibility and presence of the vertical scrollbar.</summary>
    public Bindable<ScrollBarVisibility> VerticalScrollBarVisibility { get; init; } = ScrollBarVisibility.AUTO;

    /// <summary>Controls visibility and presence of the horizontal scrollbar.</summary>
    public Bindable<ScrollBarVisibility> HorizontalScrollBarVisibility { get; init; } = ScrollBarVisibility.DISABLED;

    /// <summary>Current horizontal scroll offset in columns.</summary>
    public Bindable<int> ScrollX { get; init; } = new Signal<int>(0);

    /// <summary>Current vertical scroll offset in rows.</summary>
    public Bindable<int> ScrollY { get; init; } = new Signal<int>(0);

    /// <summary>Number of rows/columns scrolled per mouse wheel notch.</summary>
    public Bindable<int> WheelDelta { get; init; } = 3;

    /// <summary>Styling configuration for scrollbar tracks and thumbs.</summary>
    public Bindable<ScrollBarTheme> Theme { get; init; } = ScrollBarTheme.Default;

    /// <summary>Sizing constraints applied to the ScrollViewer container.</summary>
    public Bindable<Sizing> Sizing { get; init; } = default;

    /// <summary>Outer margin surrounding the ScrollViewer.</summary>
    public Bindable<Spacing> Margin { get; init; } = default;

    /// <summary>Inner padding between the ScrollViewer bounds and the viewport.</summary>
    public Bindable<Spacing> Padding { get; init; } = default;

    /// <summary>Optional background color fill for the ScrollViewer bounds.</summary>
    public Bindable<NKColor?> Background { get; init; } = default;

    /// <summary>Unconstrained natural width of the child content determined during layout.</summary>
    public int ContentWidth { get; private set; }

    /// <summary>Unconstrained natural height of the child content determined during layout.</summary>
    public int ContentHeight { get; private set; }

    /// <summary>Visible width of the clipped viewport area (excluding scrollbars and padding).</summary>
    public int ViewportWidth { get; private set; }

    /// <summary>Visible height of the clipped viewport area (excluding scrollbars and padding).</summary>
    public int ViewportHeight { get; private set; }

    /// <summary>Maximum allowable horizontal scroll offset.</summary>
    public int MaxScrollX => Math.Max(0, ContentWidth - ViewportWidth);

    /// <summary>Maximum allowable vertical scroll offset.</summary>
    public int MaxScrollY => Math.Max(0, ContentHeight - ViewportHeight);

    public ScrollViewer(IElement? element = null) {
        Element = element;
    }

    public ScrollViewer(
        Bindable<IElement?>           element,
        Bindable<ScrollBarVisibility> verticalScrollBarVisibility   = default,
        Bindable<ScrollBarVisibility> horizontalScrollBarVisibility = default,
        Bindable<int>                 scrollX                       = default,
        Bindable<int>                 scrollY                       = default,
        Bindable<int>                 wheelDelta                    = default,
        Bindable<ScrollBarTheme>      theme                         = default,
        Bindable<Sizing>              sizing                        = default,
        Bindable<Spacing>             margin                        = default,
        Bindable<Spacing>             padding                       = default,
        Bindable<NKColor?>            background                    = default
    ) {
        Element = element;

        if (verticalScrollBarVisibility.Value is not null)
            VerticalScrollBarVisibility = verticalScrollBarVisibility;

        if (horizontalScrollBarVisibility.Value is not null)
            HorizontalScrollBarVisibility = horizontalScrollBarVisibility;

        if (scrollX.Value is not null)
            ScrollX = scrollX;

        if (scrollY.Value is not null)
            ScrollY = scrollY;

        if (wheelDelta.Value is not null)
            WheelDelta = wheelDelta;

        if (theme.Value is not null)
            Theme = theme;

        Sizing     = sizing;
        Margin     = margin;
        Padding    = padding;
        Background = background;
    }

    public Size2D Measure(LayoutContext context) {
        var margin    = Margin.AsT.Resolve(context, true);
        var padding   = Padding.AsT.Resolve(context, true);
        var overheadX = margin.Horizontal + padding.Horizontal;
        var overheadY = margin.Vertical   + padding.Vertical;

        var vVis = VerticalScrollBarVisibility.AsT;
        var hVis = HorizontalScrollBarVisibility.AsT;

        var childAvailableW = hVis != ScrollBarVisibility.DISABLED
            ? int.MaxValue / 2
            : Math.Max(0, context.Parent.X - overheadX);

        var childAvailableH = vVis != ScrollBarVisibility.DISABLED
            ? int.MaxValue / 2
            : Math.Max(0, context.Parent.Y - overheadY);

        var child = Element.AsT;

        var childDesired =
            child?.Measure(
                new LayoutContext(new Size2D(childAvailableW, childAvailableH), context.Screen)
            )
            ?? Size2D.Zero;

        ContentWidth  = childDesired.X;
        ContentHeight = childDesired.Y;

        var targetW = context.Parent.X is > 0 and < int.MaxValue / 4
            ? hVis != ScrollBarVisibility.DISABLED
                ? Math.Min(context.Parent.X, childDesired.X + overheadX)
                : context.Parent.X
            : childDesired.X + overheadX;

        var targetH = context.Parent.Y is > 0 and < int.MaxValue / 4
            ? vVis != ScrollBarVisibility.DISABLED
                ? Math.Min(context.Parent.Y, childDesired.Y + overheadY)
                : context.Parent.Y
            : childDesired.Y + overheadY;

        var naturalSize = new Size2D(targetW, targetH);
        var sizing      = Sizing.AsT;

        return sizing != default ? sizing.ToSize(context, naturalSize, false) : naturalSize;
    }

    public void Render(RenderContext context, Size2D parent) {
        var layoutContext = new LayoutContext(parent, context.Size);
        var actualParent  = parent;
        var sizing        = Sizing.AsT;

        if (sizing != default)
            actualParent = sizing.ToSize(layoutContext, parent, false);

        var margin  = Margin.AsT.Resolve(layoutContext);
        var padding = Padding.AsT.Resolve(layoutContext);

        var outerOrigin = new Point2D(margin.Left, margin.Top);

        var outerSize = new Size2D(
            Math.Max(0, actualParent.X - margin.Horizontal),
            Math.Max(0, actualParent.Y - margin.Vertical)
        );

        if (outerSize.X <= 0 || outerSize.Y <= 0)
            return;

        var background = Background.AsT;

        if (background.HasValue)
            context.DrawRect(
                new AnsiChar(
                    ' ',
                    new NKStyle(NKColor.Inherit, background.Value)
                ),
                outerOrigin.X,
                outerOrigin.Y,
                outerSize.X,
                outerSize.Y,
                0
            );

        var vVis = VerticalScrollBarVisibility.AsT;
        var hVis = HorizontalScrollBarVisibility.AsT;

        var clientWidth  = Math.Max(0, outerSize.X - padding.Horizontal);
        var clientHeight = Math.Max(0, outerSize.Y - padding.Vertical);

        var childAvailableW = hVis != ScrollBarVisibility.DISABLED ? int.MaxValue / 2 : clientWidth;
        var childAvailableH = vVis != ScrollBarVisibility.DISABLED ? int.MaxValue / 2 : clientHeight;

        var child = Element.AsT;

        var childDesired = child?.Measure(
                new LayoutContext(new Size2D(childAvailableW, childAvailableH), context.Size)
            )
            ?? Size2D.Zero;

        ContentWidth  = childDesired.X;
        ContentHeight = childDesired.Y;

        var needsVScroll = vVis == ScrollBarVisibility.VISIBLE ||
            (vVis == ScrollBarVisibility.AUTO && ContentHeight > clientHeight);

        var needsHScroll = hVis == ScrollBarVisibility.VISIBLE ||
            (hVis == ScrollBarVisibility.AUTO && ContentWidth > clientWidth - (needsVScroll ? 1 : 0));

        if (!needsVScroll && vVis == ScrollBarVisibility.AUTO &&
            ContentHeight         > clientHeight - (needsHScroll ? 1 : 0))
            needsVScroll = true;

        var vBarWidth  = needsVScroll ? 1 : 0;
        var hBarHeight = needsHScroll ? 1 : 0;

        ViewportWidth  = Math.Max(0, clientWidth  - vBarWidth);
        ViewportHeight = Math.Max(0, clientHeight - hBarHeight);

        var currentScrollX = Math.Clamp(ScrollX.AsT, 0, MaxScrollX);
        var currentScrollY = Math.Clamp(ScrollY.AsT, 0, MaxScrollY);

        if (currentScrollX != ScrollX.AsT)
            ScrollX.Set(currentScrollX);

        if (currentScrollY != ScrollY.AsT)
            ScrollY.Set(currentScrollY);

        var viewportOrigin = outerOrigin + padding.Offset;

        if (child is not null && ViewportWidth > 0 && ViewportHeight > 0) {
            using var clipScope   = context.PushClip(new Rect2D(viewportOrigin, new Size2D(ViewportWidth, ViewportHeight)));
            using var offsetScope = context.PushOffset(viewportOrigin - new Point2D(currentScrollX, currentScrollY));

            child.Render(context, new Size2D(ContentWidth, ContentHeight));
        }

        var theme = Theme.AsT;

        // Render vertical scrollbar
        if (needsVScroll && outerSize.Y > 0) {
            var barX      = outerOrigin.X + outerSize.X - 1;
            var barY      = outerOrigin.Y;
            var barHeight = outerSize.Y - (needsHScroll ? 1 : 0);

            context.DrawVerticalLine(
                new AnsiChar(theme.VerticalTrackChar, theme.TrackStyle),
                barX,
                barY,
                barHeight,
                1
            );

            if (ContentHeight > 0 && barHeight > 0) {
                var thumbHeight = Math.Clamp(
                    (int)Math.Round((float)ViewportHeight * barHeight / Math.Max(ContentHeight, 1)),
                    1,
                    barHeight
                );

                var maxThumbOffset = barHeight - thumbHeight;

                var thumbOffset = MaxScrollY > 0
                    ? (int)Math.Round((float)currentScrollY / MaxScrollY * maxThumbOffset)
                    : 0;

                thumbOffset = Math.Clamp(thumbOffset, 0, maxThumbOffset);

                context.DrawVerticalLine(
                    new AnsiChar(theme.VerticalThumbChar, theme.ThumbStyle),
                    barX,
                    barY + thumbOffset,
                    thumbHeight,
                    2
                );
            }
        }

        // Render horizontal scrollbar
        if (needsHScroll && outerSize.X > 0) {
            var barY     = outerOrigin.Y + outerSize.Y - 1;
            var barX     = outerOrigin.X;
            var barWidth = outerSize.X - (needsVScroll ? 1 : 0);

            context.DrawHorizontalLine(
                new AnsiChar(theme.HorizontalTrackChar, theme.TrackStyle),
                barX,
                barY,
                barWidth,
                1
            );

            if (ContentWidth > 0 && barWidth > 0) {
                var thumbWidth = Math.Clamp(
                    (int)Math.Round((float)ViewportWidth * barWidth / Math.Max(ContentWidth, 1)),
                    1,
                    barWidth
                );

                var maxThumbOffset = barWidth - thumbWidth;

                var thumbOffset = MaxScrollX > 0
                    ? (int)Math.Round((float)currentScrollX / MaxScrollX * maxThumbOffset)
                    : 0;

                thumbOffset = Math.Clamp(thumbOffset, 0, maxThumbOffset);

                context.DrawHorizontalLine(
                    new AnsiChar(theme.HorizontalThumbChar, theme.ThumbStyle),
                    barX + thumbOffset,
                    barY,
                    thumbWidth,
                    2
                );
            }
        }

        // Corner junction cell when both scrollbars visible
        if (needsVScroll && needsHScroll && outerSize is { X: > 0, Y: > 0 })
            context.Draw(
                new AnsiChar('┘', theme.TrackStyle),
                outerOrigin.X + outerSize.X - 1,
                outerOrigin.Y + outerSize.Y - 1,
                1
            );

        // Register interactive wheel scroll target over viewport
        var wheelDelta = Math.Max(1, WheelDelta.AsT);

        context.RegisterHitTarget(
            this,
            new Rect2D(outerOrigin, outerSize),
            HitTestBehavior.TRANSLUCENT,
            onScroll: args => {
                var shift = (args.Modifiers & KeyModifiers.SHIFT) != 0;

                if (args.IsWheelUp) {
                    if (shift || (VerticalScrollBarVisibility.AsT == ScrollBarVisibility.DISABLED &&
                        HorizontalScrollBarVisibility.AsT         != ScrollBarVisibility.DISABLED))
                        ScrollBy(-wheelDelta, 0);
                    else
                        ScrollBy(0, -wheelDelta);

                    args.Handled = true;
                }
                else if (args.IsWheelDown) {
                    if (shift || (VerticalScrollBarVisibility.AsT == ScrollBarVisibility.DISABLED &&
                        HorizontalScrollBarVisibility.AsT         != ScrollBarVisibility.DISABLED))
                        ScrollBy(wheelDelta, 0);
                    else
                        ScrollBy(0, wheelDelta);

                    args.Handled = true;
                }
            }
        );
    }

    /// <summary>
    ///     Sets the scroll position to the specified coordinates, clamping within allowable
    ///     bounds.
    /// </summary>
    public void ScrollTo(int x, int y) {
        var clampedX = MaxScrollX > 0 ? Math.Clamp(x, 0, MaxScrollX) : Math.Max(0, x);
        var clampedY = MaxScrollY > 0 ? Math.Clamp(y, 0, MaxScrollY) : Math.Max(0, y);
        ScrollX.Set(clampedX);
        ScrollY.Set(clampedY);
    }

    /// <summary>
    ///     Adjusts the scroll position by the specified relative deltas.
    /// </summary>
    public void ScrollBy(int deltaX, int deltaY) {
        ScrollTo(ScrollX.AsT + deltaX, ScrollY.AsT + deltaY);
    }

    /// <summary>Scrolls directly to the topmost position (Y = 0).</summary>
    public void ScrollToTop() {
        ScrollTo(ScrollX.AsT, 0);
    }

    /// <summary>Scrolls directly to the bottommost position (Y = MaxScrollY).</summary>
    public void ScrollToBottom() {
        ScrollTo(ScrollX.AsT, MaxScrollY);
    }

    /// <summary>Scrolls directly to the leftmost position (X = 0).</summary>
    public void ScrollToLeft() {
        ScrollTo(0, ScrollY.AsT);
    }

    /// <summary>Scrolls directly to the rightmost position (X = MaxScrollX).</summary>
    public void ScrollToRight() {
        ScrollTo(MaxScrollX, ScrollY.AsT);
    }

    // Fluent builder helpers
    public ScrollViewer WithElement(IElement element) =>
        new(
            element,
            VerticalScrollBarVisibility,
            HorizontalScrollBarVisibility,
            ScrollX,
            ScrollY,
            WheelDelta,
            Theme,
            Sizing,
            Margin,
            Padding,
            Background
        );

    public ScrollViewer WithVerticalScroll(
        ScrollBarVisibility visibility = ScrollBarVisibility.AUTO
    ) =>
        new(
            Element,
            visibility,
            HorizontalScrollBarVisibility,
            ScrollX,
            ScrollY,
            WheelDelta,
            Theme,
            Sizing,
            Margin,
            Padding,
            Background
        );

    public ScrollViewer WithHorizontalScroll(
        ScrollBarVisibility visibility = ScrollBarVisibility.AUTO
    ) =>
        new(
            Element,
            VerticalScrollBarVisibility,
            visibility,
            ScrollX,
            ScrollY,
            WheelDelta,
            Theme,
            Sizing,
            Margin,
            Padding,
            Background
        );

    public ScrollViewer WithWheelDelta(int delta) =>
        new(
            Element,
            VerticalScrollBarVisibility,
            HorizontalScrollBarVisibility,
            ScrollX,
            ScrollY,
            delta,
            Theme,
            Sizing,
            Margin,
            Padding,
            Background
        );

    public ScrollViewer WithTheme(ScrollBarTheme theme) =>
        new(
            Element,
            VerticalScrollBarVisibility,
            HorizontalScrollBarVisibility,
            ScrollX,
            ScrollY,
            WheelDelta,
            theme,
            Sizing,
            Margin,
            Padding,
            Background
        );

    public ScrollViewer WithPadding(Spacing padding) =>
        new(
            Element,
            VerticalScrollBarVisibility,
            HorizontalScrollBarVisibility,
            ScrollX,
            ScrollY,
            WheelDelta,
            Theme,
            Sizing,
            Margin,
            padding,
            Background
        );

    public ScrollViewer WithMargin(Spacing margin) =>
        new(
            Element,
            VerticalScrollBarVisibility,
            HorizontalScrollBarVisibility,
            ScrollX,
            ScrollY,
            WheelDelta,
            Theme,
            Sizing,
            margin,
            Padding,
            Background
        );

    public ScrollViewer WithBackground(NKColor background) =>
        new(
            Element,
            VerticalScrollBarVisibility,
            HorizontalScrollBarVisibility,
            ScrollX,
            ScrollY,
            WheelDelta,
            Theme,
            Sizing,
            Margin,
            Padding,
            background
        );

    public ScrollViewer WithSizing(Sizing sizing) =>
        new(
            Element,
            VerticalScrollBarVisibility,
            HorizontalScrollBarVisibility,
            ScrollX,
            ScrollY,
            WheelDelta,
            Theme,
            sizing,
            Margin,
            Padding,
            Background
        );
}