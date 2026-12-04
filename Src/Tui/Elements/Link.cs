// NeoKolors
// Copyright (c) 2026 KryKom

using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Fonts;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     A declarative interactive terminal hyperlink element supporting OSC 8 escape sequences,
///     hover/focus visual states, mouse clicks, and keyboard activation.
/// </summary>
public class Link : IFocusableElement, IHighlightableElement, IElementContainer {
    private static readonly DefaultFont DEFAULT_FONT = new();

    private readonly Signal<bool> _isFocused     = new(false);
    private readonly Signal<bool> _isHighlighted = new(false);

    /// <summary>
    ///     Gets or sets the target hyperlink URL.
    /// </summary>
    public Bindable<string> Url { get; init; }

    /// <summary>
    ///     Gets or sets the visible label text. If empty, <see cref="Url" /> is displayed.
    /// </summary>
    public Bindable<string> Text { get; init; }

    /// <summary>
    ///     Gets or sets whether activating the link automatically opens <see cref="Url" />
    ///     in the default system browser. Default is <c>true</c>.
    /// </summary>
    public Bindable<bool> AutoOpen { get; init; }

    /// <summary>
    ///     Optional callback invoked when the link is clicked or activated via keyboard
    ///     (Enter/Space).
    /// </summary>
    public Bindable<Action<ElementMouseEventArgs>?> OnClick { get; init; } = default;

    /// <summary>
    ///     Optional callback invoked when the mouse pointer enters the link's bounds.
    /// </summary>
    public Bindable<Action<ElementMouseEventArgs>?> OnMouseEnter { get; init; } = default;

    /// <summary>
    ///     Optional callback invoked when the mouse pointer leaves the link's bounds.
    /// </summary>
    public Bindable<Action<ElementMouseEventArgs>?> OnMouseLeave { get; init; } = default;

    /// <summary>
    ///     Style applied when idle. Defaults to underlined cyan text.
    /// </summary>
    public Bindable<NKStyle?> NormalStyle { get; init; } =
        new NKStyle(NKColor.Cyan, styles: NKTextStyles.UNDERLINE);

    /// <summary>
    ///     Style applied while the mouse cursor hovers over the link.
    /// </summary>
    public Bindable<NKStyle?> HoverStyle { get; init; } =
        new NKStyle(NKColor.White, styles: NKTextStyles.BOLD | NKTextStyles.UNDERLINE);

    /// <summary>
    ///     Style applied while the link has keyboard focus or highlight.
    /// </summary>
    public Bindable<NKStyle?> FocusStyle { get; init; } =
        new NKStyle(NKColor.Black, NKColor.Cyan, NKTextStyles.BOLD | NKTextStyles.UNDERLINE);

    /// <summary>
    ///     Style applied while pressed down.
    /// </summary>
    public Bindable<NKStyle?> PressStyle { get; init; } = default;

    /// <summary>
    ///     Alignment of the link text within its bounds.
    /// </summary>
    public Bindable<NKAlign> TextAlign { get; init; } = default;

    /// <summary>
    ///     Sizing constraints applied to the link.
    /// </summary>
    public Bindable<Sizing> Sizing { get; init; } = default;

    /// <summary>
    ///     Gets or sets whether this link can receive keyboard focus. Default is <c>true</c>.
    /// </summary>
    public Bindable<bool> IsFocusable { get; init; } = true;

    /// <summary>
    ///     Gets or sets whether this link is enabled and interactive. Default is <c>true</c>.
    /// </summary>
    public Bindable<bool> IsEnabled { get; init; } = true;

    /// <summary>
    ///     Gets or sets the tab navigation order index. Default is <c>0</c>.
    /// </summary>
    public Bindable<int> TabIndex { get; init; } = 0;

    /// <summary>
    ///     Reactive state tracking mouse hover.
    /// </summary>
    public Bindable<bool> IsHovered { get; } = new Signal<bool>(false);

    /// <summary>
    ///     Reactive state tracking mouse press.
    /// </summary>
    public Bindable<bool> IsPressed { get; } = new Signal<bool>(false);

    /// <summary>
    ///     Reactive state tracking keyboard focus.
    /// </summary>
    public Bindable<bool> IsFocused {
        get => _isFocused;
        init => _isFocused = value.Value as Signal<bool> ?? new Signal<bool>(value.AsT);
    }

    /// <inheritdoc />
    public bool HasFocus => _isFocused.Value;

    bool IFocusableElement.IsFocusable     => IsFocusable.AsT && IsEnabled.AsT;
    int IFocusableElement. TabIndex        => TabIndex.AsT;
    bool IFocusableElement.CanReceiveFocus => IsFocusable.AsT && IsEnabled.AsT;

    /// <inheritdoc />
    public void Focus() => _isFocused.Value = true;

    /// <inheritdoc />
    public void Blur() => _isFocused.Value = false;

    /// <inheritdoc />
    public bool IsHighlighted => _isHighlighted.Value || HasFocus;

    /// <inheritdoc />
    public void SetHighlighted(bool highlighted) => _isHighlighted.Value = highlighted;

    /// <inheritdoc />
    public IEnumerable<IElement> GetChildren() {
        yield break;
    }

    public Link(
        string                         url,
        string?                        text         = null,
        Action<ElementMouseEventArgs>? onClick      = null,
        NKStyle?                       normalStyle  = null,
        NKStyle?                       hoverStyle   = null,
        NKStyle?                       focusStyle   = null,
        NKStyle?                       pressStyle   = null,
        bool                           autoOpen     = true,
        Action<ElementMouseEventArgs>? onMouseEnter = null,
        Action<ElementMouseEventArgs>? onMouseLeave = null
    ) {
        Url      = url  ?? throw new ArgumentNullException(nameof(url));
        Text     = text ?? string.Empty;
        AutoOpen = autoOpen;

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

        if (focusStyle != null)
            FocusStyle = focusStyle;

        if (pressStyle != null)
            PressStyle = pressStyle;
    }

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
        if (!IsEnabled.AsT)
            return;

        var url = Url.AsT;

        if (!string.IsNullOrEmpty(url) && AutoOpen.AsT)
            TerminalLink.OpenUrl(url);

        OnClick.AsT?.Invoke(args);
    }

    /// <inheritdoc />
    public Size2D Measure(LayoutContext context) {
        var label = GetDisplayLabel();

        if (string.IsNullOrEmpty(label))
            return Size2D.Zero;

        var contentSize = DEFAULT_FONT.GetSize(label);
        var sizing      = Sizing.AsT;

        return sizing != default ? sizing.ToSize(context, contentSize, true) : contentSize;
    }

    /// <inheritdoc />
    public void Render(RenderContext context, Size2D parent) {
        var label = GetDisplayLabel();

        if (string.IsNullOrEmpty(label))
            return;

        var url           = Url.AsT;
        var isHighlighted = IsHighlighted;

        var currentStyle = IsPressed.AsT
            ? PressStyle.AsT ?? HoverStyle.AsT ?? FocusStyle.AsT ?? NormalStyle.AsT
            : IsHovered.AsT
                ? HoverStyle.AsT ?? NormalStyle.AsT
                : isHighlighted
                    ? FocusStyle.AsT ?? NormalStyle.AsT
                    : NormalStyle.AsT;

        context.RegisterHitTarget(
            this,
            new Rect2D(0, 0, parent.X, parent.Y),
            HitTestBehavior.OPAQUE,
            Activate,
            OnMouseEnter.AsT,
            OnMouseLeave.AsT,
            isHovered: IsHovered,
            isPressed: IsPressed
        );

        var align  = TextAlign.AsT;
        var bounds = new Rect2D(Point2D.Zero, parent);

        using var linkScope = !string.IsNullOrEmpty(url) ? context.PushLink(url) : default;

        DEFAULT_FONT.DrawString(
            label,
            context,
            bounds,
            currentStyle ?? NKStyle.Default,
            align.Horizontal,
            align.Vertical,
            false,
            0
        );
    }

    private string GetDisplayLabel() {
        var text = Text.AsT;

        return string.IsNullOrEmpty(text) ? Url.AsT : text;
    }
}