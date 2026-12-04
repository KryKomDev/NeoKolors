// NeoKolors
// Copyright (c) krystof 2026

using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     An interactive button element designed to trigger dropdowns, featuring text/content
///     display,
///     an optional expand/collapse arrow, border styling, hover feedback, and click-to-toggle
///     logic.
/// </summary>
public class DropdownButton : IFocusableElement, IElementContainer, IHighlightableElement {
    private readonly Signal<bool> _isFocused     = new(false);
    private readonly Signal<bool> _isHighlighted = new(false);
    private          Signal<bool> _isOpen        = new(false);

    /// <summary>
    ///     Gets whether this dropdown button currently has keyboard focus.
    /// </summary>
    public bool HasFocus => _isFocused.Value;

    /// <summary>
    ///     Reactive focus state of the button.
    /// </summary>
    public Bindable<bool> IsFocused {
        get => _isFocused;
        init => _isFocused = value.Value as Signal<bool> ?? new Signal<bool>(value.AsT);
    }

    /// <summary>
    ///     Gets or sets whether this button can receive keyboard focus. Default is true.
    /// </summary>
    public Bindable<bool> IsFocusable { get; init; } = true;

    /// <summary>
    ///     Gets or sets whether the button accepts user interaction. Default is true.
    /// </summary>
    public Bindable<bool> IsEnabled { get; init; } = true;

    /// <summary>
    ///     Gets or sets the tab order index. Default is 0.
    /// </summary>
    public Bindable<int> TabIndex { get; init; } = 0;

    /// <summary>
    ///     Style applied when the button has keyboard focus.
    /// </summary>
    public Bindable<NKStyle?> FocusStyle { get; init; } = default;

    bool IFocusableElement.IsFocusable     => IsFocusable.AsT && IsEnabled.AsT;
    int IFocusableElement. TabIndex        => TabIndex.AsT;
    bool IFocusableElement.CanReceiveFocus => IsFocusable.AsT && IsEnabled.AsT;

    /// <inheritdoc />
    public void Focus() => _isFocused.Value = true;

    /// <inheritdoc />
    public void Blur() => _isFocused.Value = false;

    /// <summary>
    ///     Gets whether this dropdown button is currently highlighted (via keyboard focus or
    ///     selection group traversal).
    /// </summary>
    public bool IsHighlighted => _isHighlighted.Value || HasFocus;

    /// <summary>
    ///     Updates the highlight state of this dropdown button.
    /// </summary>
    public void SetHighlighted(bool highlighted) => _isHighlighted.Value = highlighted;

    /// <inheritdoc />
    public bool HandleKey(KeyEventArgs args) {
        if (!IsEnabled.AsT || !IsFocusable.AsT || args.Up)
            return false;

        if (args.Key is KeyCode.ENTER or KeyCode.SPACE or KeyCode.ARROW_DOWN) {
            _isOpen.Value = !_isOpen.Value;

            OnClick.AsT?.Invoke(
                new ElementMouseEventArgs(
                    MouseButton.LEFT,
                    Point2D.Zero,
                    Point2D.Zero,
                    KeyModifiers.NONE,
                    false,
                    true,
                    true,
                    false,
                    false,
                    this,
                    true
                )
            );

            return true;
        }

        return false;
    }

    /// <inheritdoc />
    public IEnumerable<IElement> GetChildren() {
        var c = Content.AsT;

        if (c != null)
            yield return c;
    }

    /// <summary>Text label displayed on the button.</summary>
    public Bindable<AnsiString> Label { get; init; } = new AnsiString("Select...");

    /// <summary>Optional custom child element displayed instead of simple text.</summary>
    public Bindable<IElement?> Content { get; init; } = default;

    /// <summary>Whether the dropdown is open (controls arrow glyph direction and state).</summary>
    public Bindable<bool> IsOpen {
        get => _isOpen;
        init => _isOpen = value.Value as Signal<bool> ?? new Signal<bool>(value.AsT);
    }

    /// <summary>Whether to show the expand/collapse arrow. Default is true.</summary>
    public Bindable<bool> ShowArrow { get; init; } = true;

    /// <summary>Glyph displayed when closed (default '▼'). Set to null to omit.</summary>
    public Bindable<char?> ArrowClosed { get; init; } = '▼';

    /// <summary>Glyph displayed when open (default '▲'). Set to null to omit.</summary>
    public Bindable<char?> ArrowOpen { get; init; } = '▲';

    /// <summary>Border style applied to the button perimeter.</summary>
    public Bindable<IBorderStyle?> BorderStyle { get; init; } = NKBorderStyle.GetNormal();

    /// <summary>Background color for the button.</summary>
    public Bindable<NKColor?> Background { get; init; } = default;

    /// <summary>Style applied in normal state.</summary>
    public Bindable<NKStyle?> NormalStyle { get; init; } = default;

    /// <summary>Style applied when hovered.</summary>
    public Bindable<NKStyle?> HoverStyle { get; init; } = default;

    /// <summary>Inner padding between border and text/content.</summary>
    public Bindable<Spacing> Padding { get; init; } = new Spacing(Dimension.Chars(0), Dimension.Chars(1));

    /// <summary>Outer margin surrounding the button.</summary>
    public Bindable<Spacing> Margin { get; init; } = default;

    /// <summary>Sizing constraints applied to the button.</summary>
    public Bindable<Sizing> Sizing { get; init; } = default;

    /// <summary>Optional additional action executed on click.</summary>
    public Bindable<Action<ElementMouseEventArgs>?> OnClick { get; init; } = default;

    /// <summary>Callback invoked when the mouse pointer enters the button's boundary.</summary>
    public Bindable<Action<ElementMouseEventArgs>?> OnMouseEnter { get; init; } = default;

    /// <summary>Callback invoked when the mouse pointer leaves the button's boundary.</summary>
    public Bindable<Action<ElementMouseEventArgs>?> OnMouseLeave { get; init; } = default;

    /// <summary>Reactive state tracking whether the button is hovered.</summary>
    public Bindable<bool> IsHovered { get; } = new Signal<bool>(false);

    public DropdownButton(string label = "Select...", Bindable<bool>? isOpen = null)
        : this(new AnsiString(label), isOpen) { }

    public DropdownButton(AnsiString label, Bindable<bool>? isOpen = null) {
        Label = label;

        if (isOpen.HasValue)
            IsOpen = isOpen.Value;
    }

    public DropdownButton(IElement content, Bindable<bool>? isOpen = null) {
        Content = content;

        if (isOpen.HasValue)
            IsOpen = isOpen.Value;
    }

    public Size2D Measure(LayoutContext context) {
        var padding        = Padding.AsT.Resolve(context, true);
        var margin         = Margin.AsT.Resolve(context, true);
        var borderOverhead = BorderStyle.AsT?.GetBorderBox(Size2D.Zero) ?? Size2D.Zero;

        var content = Content.AsT;
        int contentW;
        int contentH;

        if (content != null) {
            var desired = content.Measure(context);
            contentW = desired.X;
            contentH = desired.Y;
        }
        else {
            contentW = Label.AsT.Length;
            contentH = 1;
        }

        var isOpen     = IsOpen.AsT;
        var hasArrow   = ShowArrow.AsT && (isOpen ? ArrowOpen.AsT != null : ArrowClosed.AsT != null);
        var arrowExtra = hasArrow ? 2 : 0;

        var naturalW = contentW + arrowExtra       + padding.Horizontal + borderOverhead.X + margin.Horizontal;
        var naturalH = contentH + padding.Vertical + borderOverhead.Y   + margin.Vertical;

        var naturalSize = new Size2D(naturalW, naturalH);
        var sizing      = Sizing.AsT;

        return sizing != default ? sizing.ToSize(context, naturalSize, false) : naturalSize;
    }

    public void Render(RenderContext context, Size2D parent) {
        var layoutContext = new LayoutContext(parent, context.Size);
        var actualParent  = parent;
        var sizing        = Sizing.AsT;

        if (sizing != default)
            actualParent = sizing.ToSize(layoutContext, parent, false);

        var margin      = Margin.AsT.Resolve(layoutContext);
        var padding     = Padding.AsT.Resolve(layoutContext);
        var borderStyle = BorderStyle.AsT;

        var outerOrigin = new Point2D(margin.Left, margin.Top);

        var outerSize = new Size2D(
            Math.Max(0, actualParent.X - margin.Horizontal),
            Math.Max(0, actualParent.Y - margin.Vertical)
        );

        if (outerSize.X <= 0 || outerSize.Y <= 0)
            return;

        var isOpen    = IsOpen.AsT;
        var hasArrow  = ShowArrow.AsT && (isOpen ? ArrowOpen.AsT != null : ArrowClosed.AsT != null);
        var arrowChar = isOpen ? ArrowOpen.AsT : ArrowClosed.AsT;

        var isHovered = IsHovered.AsT;
        var isFocused = IsHighlighted;

        var activeStyle = (isHovered
            ? HoverStyle.AsT
            : isFocused
                ? FocusStyle.AsT ?? (NormalStyle.AsT.HasValue
                    ? NormalStyle.AsT.Value with { Styles = NormalStyle.AsT.Value.Styles | NKTextStyles.BOLD }
                    : new NKStyle(NKColor.FromRgb(255, 255, 255), NKColor.FromRgb(30, 90, 160)))
                : NormalStyle.AsT) ?? NKStyle.Inherit;

        var background = Background.AsT;

        if (activeStyle.BColor.IsDefault && !background.HasValue)
            activeStyle = activeStyle with { BColor = NKColor.Inherit };
        else if (background.HasValue && (activeStyle.BColor.IsInherit || activeStyle.BColor.IsDefault))
            activeStyle = activeStyle with { BColor = background.Value };

        // Background fill
        var effectiveBg = background is { IsInherit: false }
            ? background.Value
            : activeStyle.BColor is { IsInherit: false, IsDefault: false }
                ? activeStyle.BColor
                : (NKColor?)null;

        if (effectiveBg.HasValue)
            context.DrawRect(
                new AnsiChar(' ', new NKStyle(NKColor.Inherit, effectiveBg.Value)),
                outerOrigin.X,
                outerOrigin.Y,
                outerSize.X,
                outerSize.Y,
                0
            );

        // Border
        if (borderStyle != null && outerSize is { X: > 0, Y: > 0 })
            borderStyle.Draw(
                new Rect2D(context.Origin + outerOrigin, outerSize),
                context.Canvas,
                context.ZIndex
            );

        var contentBox = borderStyle?.GetContentBox(outerSize) ?? new Rect2D(Point2D.Zero, outerSize);

        var innerSize = new Size2D(
            Math.Max(0, contentBox.SizeX - padding.Horizontal),
            Math.Max(0, contentBox.SizeY - padding.Vertical)
        );

        var innerOrigin = outerOrigin + contentBox.Lower + padding.Offset;

        var content = Content.AsT;

        if (content != null) {
            if (innerSize is { X: > 0, Y: > 0 }) {
                var contentW = Math.Max(0, innerSize.X - (hasArrow ? 2 : 0));

                using (context.PushOffset(innerOrigin)) {
                    using var bg = background.HasValue ? context.PushBackground(background.Value) : default;
                    using var st = context.PushStyle(activeStyle);
                    content.Render(context, new Size2D(contentW, innerSize.Y));
                }
            }
        }
        else {
            var label          = Label.AsT;
            var availableTextW = Math.Max(0, innerSize.X - (hasArrow ? 2 : 0));

            var fitted = label.Length > availableTextW
                ? availableTextW > 1 ? label.Substring(0, availableTextW - 1) + "…" : label.Substring(0, availableTextW)
                : label;

            if (innerSize is { X: > 0, Y: > 0 })
                context.Draw(ComposeWithBaseStyle(fitted, activeStyle), innerOrigin.X, innerOrigin.Y, 1);
        }

        // Draw arrow if enabled
        if (hasArrow && arrowChar.HasValue && innerSize.X > 1) {
            var arrowX = innerOrigin.X + innerSize.X - 1;
            context.Draw(new AnsiChar(arrowChar.Value, activeStyle), arrowX, innerOrigin.Y, 1);
        }

        // Register click hit target
        context.RegisterHitTarget(
            this,
            new Rect2D(outerOrigin, outerSize),
            isHovered: IsHovered,
            onClick: args => {
                _isOpen.Value = !_isOpen.Value;
                OnClick.AsT?.Invoke(args);
            },
            onMouseEnter: OnMouseEnter.AsT,
            onMouseLeave: OnMouseLeave.AsT
        );
    }

    internal static AnsiString ComposeWithBaseStyle(AnsiString text, NKStyle baseStyle) {
        if (text.Length == 0 || text.Styles.Length == 0)
            return new AnsiString(text.Plain, baseStyle);

        return text.ModifyStyle(
            s => new NKStyle(
                s.IsFColorDefault || s.IsFColorInherit ? baseStyle.FColor : s.FColor,
                s.IsBColorDefault || s.IsBColorInherit ? baseStyle.BColor : s.BColor,
                s.Styles | baseStyle.Styles,
                underlineStyle: baseStyle.Underline.With(s.Underline)
            )
        );
    }

    public DropdownButton WithShowArrow(bool show = true) =>
        new(Label, IsOpen) {
            Content      = Content, ShowArrow         = show, ArrowClosed       = ArrowClosed, ArrowOpen = ArrowOpen,
            BorderStyle  = BorderStyle, Background    = Background, NormalStyle = NormalStyle,
            HoverStyle   = HoverStyle, Padding        = Padding, Margin         = Margin, Sizing = Sizing, OnClick = OnClick,
            OnMouseEnter = OnMouseEnter, OnMouseLeave = OnMouseLeave
        };

    public DropdownButton WithoutArrow() => WithShowArrow(false);

    public DropdownButton WithLabel(AnsiString label) =>
        new(label, IsOpen) {
            Content      = Content, ShowArrow         = ShowArrow, ArrowClosed  = ArrowClosed, ArrowOpen = ArrowOpen,
            BorderStyle  = BorderStyle, Background    = Background, NormalStyle = NormalStyle,
            HoverStyle   = HoverStyle, Padding        = Padding, Margin         = Margin, Sizing = Sizing, OnClick = OnClick,
            OnMouseEnter = OnMouseEnter, OnMouseLeave = OnMouseLeave
        };

    public DropdownButton WithBorderStyle(IBorderStyle? borderStyle) =>
        new(Label, IsOpen) {
            Content      = Content, ShowArrow         = ShowArrow, ArrowClosed  = ArrowClosed, ArrowOpen = ArrowOpen,
            BorderStyle  = borderStyle, Background    = Background, NormalStyle = NormalStyle,
            HoverStyle   = HoverStyle, Padding        = Padding, Margin         = Margin, Sizing = Sizing, OnClick = OnClick,
            OnMouseEnter = OnMouseEnter, OnMouseLeave = OnMouseLeave
        };

    public DropdownButton WithBackground(NKColor background) =>
        new(Label, IsOpen) {
            Content      = Content, ShowArrow         = ShowArrow, ArrowClosed  = ArrowClosed, ArrowOpen = ArrowOpen,
            BorderStyle  = BorderStyle, Background    = background, NormalStyle = NormalStyle,
            HoverStyle   = HoverStyle, Padding        = Padding, Margin         = Margin, Sizing = Sizing, OnClick = OnClick,
            OnMouseEnter = OnMouseEnter, OnMouseLeave = OnMouseLeave
        };

    public DropdownButton WithPadding(Spacing padding) =>
        new(Label, IsOpen) {
            Content      = Content, ShowArrow         = ShowArrow, ArrowClosed  = ArrowClosed, ArrowOpen = ArrowOpen,
            BorderStyle  = BorderStyle, Background    = Background, NormalStyle = NormalStyle,
            HoverStyle   = HoverStyle, Padding        = padding, Margin         = Margin, Sizing = Sizing, OnClick = OnClick,
            OnMouseEnter = OnMouseEnter, OnMouseLeave = OnMouseLeave
        };

    public DropdownButton WithMargin(Spacing margin) =>
        new(Label, IsOpen) {
            Content      = Content, ShowArrow         = ShowArrow, ArrowClosed  = ArrowClosed, ArrowOpen = ArrowOpen,
            BorderStyle  = BorderStyle, Background    = Background, NormalStyle = NormalStyle,
            HoverStyle   = HoverStyle, Padding        = Padding, Margin         = margin, Sizing = Sizing, OnClick = OnClick,
            OnMouseEnter = OnMouseEnter, OnMouseLeave = OnMouseLeave
        };

    public DropdownButton WithSizing(Sizing sizing) =>
        new(Label, IsOpen) {
            Content      = Content, ShowArrow         = ShowArrow, ArrowClosed  = ArrowClosed, ArrowOpen = ArrowOpen,
            BorderStyle  = BorderStyle, Background    = Background, NormalStyle = NormalStyle,
            HoverStyle   = HoverStyle, Padding        = Padding, Margin         = Margin, Sizing = sizing, OnClick = OnClick,
            OnMouseEnter = OnMouseEnter, OnMouseLeave = OnMouseLeave
        };

    public DropdownButton WithOnClick(Action<ElementMouseEventArgs> onClick) =>
        new(Label, IsOpen) {
            Content      = Content, ShowArrow         = ShowArrow, ArrowClosed  = ArrowClosed, ArrowOpen = ArrowOpen,
            BorderStyle  = BorderStyle, Background    = Background, NormalStyle = NormalStyle,
            HoverStyle   = HoverStyle, Padding        = Padding, Margin         = Margin, Sizing = Sizing, OnClick = onClick,
            OnMouseEnter = OnMouseEnter, OnMouseLeave = OnMouseLeave
        };
}