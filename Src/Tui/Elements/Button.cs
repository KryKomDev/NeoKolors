// NeoKolors
// Copyright (c) krystof 2026

using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     A declarative interactive button element with visual hover, press, and keyboard focus
///     state transitions.
/// </summary>
public class Button : IFocusableElement, IElementContainer, IHighlightableElement {
    private readonly Signal<bool> _isFocused     = new(false);
    private readonly Signal<bool> _isHighlighted = new(false);

    /// <summary>
    ///     Gets or sets the inner content of the button.
    /// </summary>
    public IElement Content { get; set; }

    /// <summary>
    ///     Callback invoked when the button is clicked or activated via keyboard (Enter/Space).
    /// </summary>
    public Bindable<Action<ElementMouseEventArgs>?> OnClick { get; init; } = default;

    /// <summary>
    ///     Callback invoked when the mouse pointer enters the button's boundary.
    /// </summary>
    public Bindable<Action<ElementMouseEventArgs>?> OnMouseEnter { get; init; } = default;

    /// <summary>
    ///     Callback invoked when the mouse pointer leaves the button's boundary.
    /// </summary>
    public Bindable<Action<ElementMouseEventArgs>?> OnMouseLeave { get; init; } = default;

    /// <summary>
    ///     Style applied when the button is idle.
    /// </summary>
    public Bindable<NKStyle?> NormalStyle { get; init; } = default;

    /// <summary>
    ///     Style applied when the cursor is hovering over the button.
    /// </summary>
    public Bindable<NKStyle?> HoverStyle { get; init; } = default;

    /// <summary>
    ///     Style applied while the button is pressed down.
    /// </summary>
    public Bindable<NKStyle?> PressStyle { get; init; } = default;

    /// <summary>
    ///     Style applied while the button has keyboard focus.
    /// </summary>
    public Bindable<NKStyle?> FocusStyle { get; init; } = default;

    /// <summary>
    ///     Border style applied while the button has keyboard focus.
    /// </summary>
    public Bindable<IBorderStyle?> FocusBorderStyle { get; init; } = default;

    /// <summary>
    ///     Border style enclosing the button.
    /// </summary>
    public Bindable<IBorderStyle?> BorderStyle { get; init; } = NKBorderStyle.GetNormal();

    /// <summary>
    ///     Internal padding between the button border and its content.
    /// </summary>
    public Bindable<Spacing> Padding { get; init; } = new Spacing(Dimension.Chars(0), Dimension.Chars(1));

    /// <summary>
    ///     Margin outside the button border.
    /// </summary>
    public Bindable<Spacing> Margin { get; init; } = default;

    /// <summary>
    ///     Background color of the button.
    /// </summary>
    public Bindable<NKColor?> Background { get; init; } = default;

    /// <summary>
    ///     Optional OSC 8 hyperlink URL associated with this button.
    /// </summary>
    public Bindable<string?> LinkUrl { get; init; } = default;

    /// <summary>
    ///     Gets or sets whether activating the button automatically opens <see cref="LinkUrl" />
    ///     in the system browser. Default is <c>true</c>.
    /// </summary>
    public Bindable<bool> AutoOpenLink { get; init; } = true;

    /// <summary>
    ///     Reactive state tracking hover.
    /// </summary>
    public Bindable<bool> IsHovered { get; } = new Signal<bool>(false);

    /// <summary>
    ///     Reactive state tracking press.
    /// </summary>
    public Bindable<bool> IsPressed { get; } = new Signal<bool>(false);

    /// <summary>
    ///     Reactive state tracking focus.
    /// </summary>
    public Bindable<bool> IsFocused {
        get => _isFocused;
        init => _isFocused = value.Value as Signal<bool> ?? new Signal<bool>(value.AsT);
    }

    /// <summary>
    ///     Gets whether this button currently has keyboard focus.
    /// </summary>
    public bool HasFocus => _isFocused.Value;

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

    bool IFocusableElement.IsFocusable     => IsFocusable.AsT && IsEnabled.AsT;
    int IFocusableElement. TabIndex        => TabIndex.AsT;
    bool IFocusableElement.CanReceiveFocus => IsFocusable.AsT && IsEnabled.AsT;

    /// <inheritdoc />
    public void Focus() => _isFocused.Value = true;

    /// <inheritdoc />
    public void Blur() => _isFocused.Value = false;

    /// <summary>
    ///     Gets whether this button is currently highlighted (via keyboard focus or selection
    ///     group traversal).
    /// </summary>
    public bool IsHighlighted => _isHighlighted.Value || HasFocus;

    /// <summary>
    ///     Updates the highlight state of this button.
    /// </summary>
    public void SetHighlighted(bool highlighted) => _isHighlighted.Value = highlighted;

    /// <inheritdoc />
    public bool HandleKey(KeyEventArgs args) {
        if (!IsEnabled.AsT || !IsFocusable.AsT || args.Up)
            return false;

        if (args.Key is KeyCode.ENTER or KeyCode.SPACE) {
            Activate(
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

    private void Activate(ElementMouseEventArgs args) {
        var url = LinkUrl.AsT;

        if (!string.IsNullOrEmpty(url) && AutoOpenLink.AsT)
            TerminalLink.OpenUrl(url);

        OnClick.AsT?.Invoke(args);
    }

    /// <inheritdoc />
    public IEnumerable<IElement> GetChildren() {
        if (Content != null)
            yield return Content;
    }

    public Button(
        IElement                       content,
        Action<ElementMouseEventArgs>? onClick          = null,
        NKStyle?                       normalStyle      = null,
        NKStyle?                       hoverStyle       = null,
        NKStyle?                       pressStyle       = null,
        IBorderStyle?                  borderStyle      = null,
        Spacing?                       padding          = null,
        Spacing?                       margin           = null,
        NKColor?                       background       = null,
        NKStyle?                       focusStyle       = null,
        IBorderStyle?                  focusBorderStyle = null,
        Action<ElementMouseEventArgs>? onMouseEnter     = null,
        Action<ElementMouseEventArgs>? onMouseLeave     = null,
        string?                        linkUrl          = null,
        bool                           autoOpenLink     = true
    ) {
        Content = content ?? throw new ArgumentNullException(nameof(content));

        if (onClick != null)
            OnClick = onClick;

        if (onMouseEnter != null)
            OnMouseEnter = onMouseEnter;

        if (onMouseLeave != null)
            OnMouseLeave = onMouseLeave;

        if (normalStyle != null)
            NormalStyle = normalStyle;

        if (hoverStyle != null)
            HoverStyle = hoverStyle;

        if (pressStyle != null)
            PressStyle = pressStyle;

        if (borderStyle != null)
            BorderStyle = borderStyle;

        if (padding != null)
            Padding = padding.Value;

        if (margin != null)
            Margin = margin.Value;

        if (background != null)
            Background = background;

        if (focusStyle != null)
            FocusStyle = focusStyle;

        if (focusBorderStyle != null)
            FocusBorderStyle = focusBorderStyle;

        if (linkUrl != null)
            LinkUrl = linkUrl;

        AutoOpenLink = autoOpenLink;
    }

    /// <summary>
    ///     Convenience factory method creating a button displaying the specified text.
    /// </summary>
    public static Button FromText(
        AnsiString                     text,
        Action<ElementMouseEventArgs>? onClick          = null,
        NKStyle?                       normalStyle      = null,
        NKStyle?                       hoverStyle       = null,
        NKStyle?                       pressStyle       = null,
        IBorderStyle?                  borderStyle      = null,
        NKStyle?                       focusStyle       = null,
        IBorderStyle?                  focusBorderStyle = null,
        Action<ElementMouseEventArgs>? onMouseEnter     = null,
        Action<ElementMouseEventArgs>? onMouseLeave     = null
    ) {
        var defaultStyle = normalStyle ?? NKStyle.Inherit;
        var styledText   = text.Styles.Length == 0 ? new AnsiString(text.Plain, defaultStyle) : text;

        return new Button(
            new Text(styledText),
            onClick,
            normalStyle,
            hoverStyle,
            pressStyle,
            borderStyle,
            focusStyle: focusStyle,
            focusBorderStyle: focusBorderStyle,
            onMouseEnter: onMouseEnter,
            onMouseLeave: onMouseLeave
        );
    }

    /// <summary>
    ///     Convenience factory method creating a button displaying the specified text.
    /// </summary>
    public static Button FromText(
        string                         text,
        Action<ElementMouseEventArgs>? onClick          = null,
        NKStyle?                       normalStyle      = null,
        NKStyle?                       hoverStyle       = null,
        NKStyle?                       pressStyle       = null,
        IBorderStyle?                  borderStyle      = null,
        NKStyle?                       focusStyle       = null,
        IBorderStyle?                  focusBorderStyle = null,
        Action<ElementMouseEventArgs>? onMouseEnter     = null,
        Action<ElementMouseEventArgs>? onMouseLeave     = null
    ) =>
        new(
            new Text(new AnsiString(text, normalStyle ?? NKStyle.Inherit)),
            onClick,
            normalStyle,
            hoverStyle,
            pressStyle,
            borderStyle,
            focusStyle: focusStyle,
            focusBorderStyle: focusBorderStyle,
            onMouseEnter: onMouseEnter,
            onMouseLeave: onMouseLeave
        );

    /// <summary>
    ///     Creates an interactive hyperlink button displaying the specified label or URL,
    ///     emitting OSC 8 hyperlink escape sequences and opening the URL when activated.
    /// </summary>
    public static Button Link(
        string                         url,
        string?                        text        = null,
        Action<ElementMouseEventArgs>? onClick     = null,
        NKStyle?                       normalStyle = null,
        NKStyle?                       hoverStyle  = null,
        NKStyle?                       focusStyle  = null,
        IBorderStyle?                  borderStyle = null,
        bool                           autoOpen    = true
    ) {
        var label         = string.IsNullOrEmpty(text) ? url : text;
        var defaultNormal = normalStyle ?? new NKStyle(NKColor.Cyan,  styles: NKTextStyles.UNDERLINE);
        var defaultHover  = hoverStyle  ?? new NKStyle(NKColor.White, NKColor.DarkCyan, NKTextStyles.BOLD | NKTextStyles.UNDERLINE);
        var defaultFocus  = focusStyle  ?? new NKStyle(NKColor.Black, NKColor.Cyan,     NKTextStyles.BOLD | NKTextStyles.UNDERLINE);

        return new Button(
            new Text(new AnsiString(label)),
            onClick,
            defaultNormal,
            defaultHover,
            focusStyle: defaultFocus,
            borderStyle: borderStyle ?? NKBorderStyle.GetBorderless(),
            padding: borderStyle is null ? Spacing.Zero : null,
            linkUrl: url,
            autoOpenLink: autoOpen
        );
    }

    public Size2D Measure(LayoutContext context) {
        var border = new Border(
            Content,
            style: BorderStyle.AsT!,
            padding: Padding.AsT,
            margin: Margin.AsT
        );

        return border.Measure(context);
    }

    public void Render(RenderContext context, Size2D parent) {
        var isFocused = IsHighlighted;

        var currentStyle = IsPressed.AsT
            ? PressStyle.AsT ?? HoverStyle.AsT ?? FocusStyle.AsT ?? NormalStyle.AsT
            : IsHovered.AsT
                ? HoverStyle.AsT ?? NormalStyle.AsT
                : isFocused
                    ? FocusStyle.AsT ?? (NormalStyle.AsT.HasValue
                        ? NormalStyle.AsT.Value with { Styles = NormalStyle.AsT.Value.Styles | NKTextStyles.BOLD }
                        : new NKStyle(NKColor.FromRgb(255, 255, 255), NKColor.FromRgb(30, 90, 160)))
                    : NormalStyle.AsT;

        if (currentStyle is { BColor.IsDefault: true } && !Background.AsT.HasValue)
            currentStyle = currentStyle.Value with { BColor = NKColor.Inherit };

        var effectiveBorder = isFocused && FocusBorderStyle.AsT != null
            ? FocusBorderStyle.AsT
            : BorderStyle.AsT!;

        var bg = Background.AsT;

        if (!bg.HasValue && currentStyle is { BColor: { IsInherit: false, IsDefault: false } })
            bg = currentStyle.Value.BColor;

        var border = new Border(
            Content,
            style: effectiveBorder,
            padding: Padding.AsT,
            margin: Margin.AsT,
            background: bg
        );

        var hasLink = !string.IsNullOrEmpty(LinkUrl.AsT);

        context.RegisterHitTarget(
            this,
            new Rect2D(0, 0, parent.X, parent.Y),
            HitTestBehavior.OPAQUE,
            (hasLink && AutoOpenLink.AsT) || OnClick.AsT != null ? Activate : null,
            OnMouseEnter.AsT,
            OnMouseLeave.AsT,
            isHovered: IsHovered,
            isPressed: IsPressed
        );

        using var linkScope = hasLink ? context.PushLink(LinkUrl.AsT) : default;

        if (currentStyle.HasValue) {
            using var _ = context.PushStyle(currentStyle.Value);
            border.Render(context, parent);
        }
        else {
            border.Render(context, parent);
        }
    }
}