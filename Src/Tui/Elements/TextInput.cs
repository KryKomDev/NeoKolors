// NeoKolors
// Copyright (c) krystof 2026

using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     A declarative interactive text input element supporting text entry, cursor positioning,
///     blinking, horizontal viewport scrolling, password masking, placeholder text, and focus
///     management.
/// </summary>
public class TextInput : IFocusableElement, ITickableElement {

    private readonly Signal<string> _text;
    private readonly Signal<bool>   _isFocused;
    private readonly Signal<int>    _cursorPosition;

    private TimeSpan _blinkTimer    = TimeSpan.Zero;
    private bool     _cursorVisible = true;
    private int      _scrollOffset  = 0;

    /// <inheritdoc />
    public bool HasFocus => _isFocused.Value;

    /// <summary>
    ///     Gets the reactive text content of the input field.
    /// </summary>
    public Bindable<string> Text {
        get => _text;
        init => _text = value.Value as Signal<string> ?? new Signal<string>(value.AsT ?? string.Empty);
    }

    /// <summary>
    ///     Gets or sets the placeholder text displayed when the input is empty.
    /// </summary>
    public Bindable<string?> Placeholder { get; init; } = default;

    /// <summary>
    ///     Gets the reactive focus state of the input field.
    /// </summary>
    public Bindable<bool> IsFocused {
        get => _isFocused;
        init => _isFocused = value.Value as Signal<bool> ?? new Signal<bool>(value.AsT);
    }

    /// <summary>
    ///     Gets the reactive active state of the input field. Alias for <see cref="IsFocused" />.
    /// </summary>
    public Bindable<bool> IsActive {
        get => _isFocused;
        init => _isFocused = value.Value as Signal<bool> ?? new Signal<bool>(value.AsT);
    }

    /// <summary>
    ///     Gets or sets whether clicking or pressing down on the input field automatically focuses
    ///     it when inactive.
    ///     Default is <c>true</c>.
    /// </summary>
    public Bindable<bool> AutoFocusOnClick { get; init; } = true;

    /// <summary>
    ///     Gets or sets whether clicking anywhere outside of this active input automatically
    ///     blurs/deactivates it.
    ///     Default is <c>false</c>.
    /// </summary>
    public Bindable<bool> BlurOnClickOutside { get; init; } = false;

    /// <summary>
    ///     Gets the reactive cursor character index within <see cref="Text" />.
    /// </summary>
    public Bindable<int> CursorPosition {
        get => _cursorPosition;
        init => _cursorPosition = value.Value as Signal<int> ?? new Signal<int>(Math.Max(0, value.AsT));
    }

    /// <summary>
    ///     Gets or sets whether the input field accepts user interaction. Default is <c>true</c>.
    /// </summary>
    public Bindable<bool> IsEnabled { get; init; } = true;

    /// <summary>
    ///     Gets or sets whether the text content is read-only. When <c>true</c>, navigation is
    ///     permitted
    ///     but typing and deletion are prevented. Default is <c>false</c>.
    /// </summary>
    public Bindable<bool> IsReadOnly { get; init; } = false;

    /// <summary>
    ///     Gets or sets whether characters should be masked (e.g. for password entry). Default is
    ///     <c>false</c>.
    /// </summary>
    public Bindable<bool> IsPassword { get; init; } = false;

    /// <summary>
    ///     Gets or sets the glyph used to mask text when <see cref="IsPassword" /> is enabled.
    ///     Default is <c>'*'</c>.
    /// </summary>
    public Bindable<char> MaskChar { get; init; } = '*';

    /// <summary>
    ///     Gets or sets the maximum length of text allowed in this input field. Default is
    ///     <c>null</c> (unlimited).
    /// </summary>
    public Bindable<int?> MaxLength { get; init; } = default;

    /// <summary>
    ///     Gets or sets the glyph rendered for the cursor when at the end of the text. Default is
    ///     space (<c>' '</c>).
    /// </summary>
    public Bindable<char> CursorChar { get; init; } = ' ';

    /// <summary>
    ///     Gets or sets the blink interval for the cursor when focused. Default is 530ms.
    /// </summary>
    public TimeSpan CursorBlinkRate { get; set; } = TimeSpan.FromMilliseconds(530);

    /// <summary>
    ///     Gets the current horizontal character scroll offset of the viewport.
    /// </summary>
    public int ScrollOffset => _scrollOffset;

    /// <summary>
    ///     Gets or sets the visual style configuration for this text input element.
    ///     Defaults to <see cref="TextInputStyle.Default" />.
    /// </summary>
    public Bindable<TextInputStyle> Style { get; init; } = TextInputStyle.Default;

    /// <summary>
    ///     Gets or sets the border style enclosing the text input box.
    /// </summary>
    public Bindable<IBorderStyle?> BorderStyle { get; init; } = default;

    /// <summary>
    ///     Gets or sets the explicit background color. Defaults to <c>null</c> (inherits canvas
    ///     background).
    /// </summary>
    public Bindable<NKColor?> Background { get; init; } = default;

    /// <summary>
    ///     Gets or sets the background color fill applied when the input field is focused.
    ///     Defaults to <c>null</c>.
    /// </summary>
    public Bindable<NKColor?> FocusedBackground { get; init; } = default;

    /// <summary>
    ///     Gets or sets internal padding between the border and text viewport. Default is
    ///     <c>(0, 1)</c>.
    /// </summary>
    public Bindable<Spacing?> Padding { get; init; } = default;

    /// <summary>
    ///     Gets or sets the margin surrounding the text input element.
    /// </summary>
    public Bindable<Spacing> Margin { get; init; } = default;

    /// <summary>
    ///     Gets or sets sizing constraints applied to the input element.
    /// </summary>
    public Bindable<Sizing> Sizing { get; init; } = default;

    /// <summary>
    ///     Gets or sets styling applied in normal unfocused state.
    /// </summary>
    public Bindable<NKStyle?> NormalStyle { get; init; } = default;

    /// <summary>
    ///     Gets or sets styling applied when the input is focused.
    /// </summary>
    public Bindable<NKStyle?> FocusedStyle { get; init; } = default;

    /// <summary>
    ///     Gets or sets styling applied to the placeholder text.
    /// </summary>
    public Bindable<NKStyle?> PlaceholderStyle { get; init; } = default;

    /// <summary>
    ///     Gets or sets custom styling applied to the active cursor cell.
    /// </summary>
    public Bindable<NKStyle?> CursorStyle { get; init; } = default;

    /// <summary>
    ///     Gets or sets styling applied when the input is disabled.
    /// </summary>
    public Bindable<NKStyle?> DisabledStyle { get; init; } = default;

    /// <summary>
    ///     Callback invoked whenever the text content is changed.
    /// </summary>
    public Action<string>? OnTextChanged { get; set; } = default;

    /// <summary>
    ///     Callback invoked when the Enter or Return key is pressed.
    /// </summary>
    public Action<string>? OnSubmit { get; set; } = default;

    /// <summary>
    ///     Callback invoked whenever the focus state changes.
    /// </summary>
    public Action<bool>? OnFocusChanged { get; set; } = default;

    /// <summary>
    ///     Optional callback invoked when the input element is clicked.
    /// </summary>
    public Action<ElementMouseEventArgs>? OnClick { get; set; } = default;

    /// <summary>
    ///     Initializes a new instance of the <see cref="TextInput" /> class.
    /// </summary>
    /// <param name="initialText">Initial text string.</param>
    /// <param name="placeholder">Optional placeholder text shown when empty.</param>
    /// <param name="style">Optional visual style configuration.</param>
    /// <param name="isFocused">Optional external bindable focus signal.</param>
    /// <param name="onTextChanged">Optional text changed callback.</param>
    /// <param name="onSubmit">Optional enter key submit callback.</param>
    /// <param name="onFocusChanged">Optional focus changed callback.</param>
    /// <param name="onClick">Optional click callback.</param>
    /// <param name="autoFocusOnClick">Optional setting for auto-focusing on click when inactive.</param>
    /// <param name="blurOnClickOutside">Optional setting for blurring on click outside.</param>
    public TextInput(
        string                         initialText        = "",
        string?                        placeholder        = null,
        TextInputStyle?                style              = null,
        Bindable<bool>?                isFocused          = null,
        Action<string>?                onTextChanged      = null,
        Action<string>?                onSubmit           = null,
        Action<bool>?                  onFocusChanged     = null,
        Action<ElementMouseEventArgs>? onClick            = null,
        Bindable<bool>?                autoFocusOnClick   = null,
        Bindable<bool>?                blurOnClickOutside = null
    ) {
        var startText = initialText ?? string.Empty;
        _text           = new Signal<string>(startText);
        _cursorPosition = new Signal<int>(startText.Length);

        _isFocused = isFocused.HasValue
            ? isFocused.Value.Value as Signal<bool> ?? new Signal<bool>(isFocused.Value.AsT)
            : new Signal<bool>(false);

        if (style != null)
            Style = style;

        if (placeholder != null)
            Placeholder = placeholder;

        if (onTextChanged != null)
            OnTextChanged = onTextChanged;

        if (onSubmit != null)
            OnSubmit = onSubmit;

        if (onFocusChanged != null)
            OnFocusChanged = onFocusChanged;

        if (onClick != null)
            OnClick = onClick;

        if (autoFocusOnClick.HasValue)
            AutoFocusOnClick = autoFocusOnClick.Value;

        if (blurOnClickOutside.HasValue)
            BlurOnClickOutside = blurOnClickOutside.Value;
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="TextInput" /> class with positional focus
    ///     binding.
    /// </summary>
    public TextInput(
        string                         initialText,
        string?                        placeholder,
        Bindable<bool>                 isFocused,
        Action<string>?                onTextChanged      = null,
        Action<string>?                onSubmit           = null,
        Action<bool>?                  onFocusChanged     = null,
        Action<ElementMouseEventArgs>? onClick            = null,
        Bindable<bool>?                autoFocusOnClick   = null,
        Bindable<bool>?                blurOnClickOutside = null
    ) : this(
        initialText,
        placeholder,
        null,
        isFocused,
        onTextChanged,
        onSubmit,
        onFocusChanged,
        onClick,
        autoFocusOnClick,
        blurOnClickOutside
    ) { }

    /// <summary>
    ///     Activates this text input element. Alias for <see cref="Focus" />.
    /// </summary>
    public void Activate() => Focus();

    /// <summary>
    ///     Deactivates this text input element. Alias for <see cref="Blur" />.
    /// </summary>
    public void Deactivate() => Blur();

    /// <summary>
    ///     Focuses this text input element and resets the cursor blink cycle.
    /// </summary>
    public void Focus() {
        if (!IsEnabled.AsT)
            return;

        if (!_isFocused.Value) {
            _isFocused.Value = true;
            ResetBlink();
            OnFocusChanged?.Invoke(true);
        }
    }

    /// <summary>
    ///     Blurs this text input element, clearing focus and hiding the cursor.
    /// </summary>
    public void Blur() {
        if (_isFocused.Value) {
            _isFocused.Value = false;
            _cursorVisible   = false;
            _blinkTimer      = TimeSpan.Zero;
            OnFocusChanged?.Invoke(false);
        }
    }

    /// <summary>
    ///     Clears the text input content and resets the cursor position to zero.
    /// </summary>
    public void Clear() => SetText(string.Empty);

    /// <summary>
    ///     Sets the text content of the input field, clamping cursor position and firing change
    ///     events.
    /// </summary>
    /// <param name="text">The new text value.</param>
    public void SetText(string text) {
        var newText   = text ?? string.Empty;
        var maxLength = MaxLength.AsT;

        if (maxLength.HasValue && newText.Length > maxLength.Value)
            newText = newText[..maxLength.Value];

        _text.Value           = newText;
        _cursorPosition.Value = Math.Clamp(_cursorPosition.Value, 0, newText.Length);
        ResetBlink();
        OnTextChanged?.Invoke(newText);
    }

    /// <summary>
    ///     Processes an incoming console key event for navigation, typing, backspace, and
    ///     deletion.
    /// </summary>
    /// <param name="keyInfo">The standard console key info.</param>
    /// <returns><c>true</c> if the key event was consumed; otherwise, <c>false</c>.</returns>
    public bool HandleKey(ConsoleKeyInfo keyInfo) => HandleKey(new KeyEventArgs(keyInfo));

    /// <summary>
    ///     Processes an incoming NeoKolors <see cref="KeyEventArgs" />.
    /// </summary>
    /// <param name="args">The key event arguments.</param>
    /// <returns><c>true</c> if the key event was consumed; otherwise, <c>false</c>.</returns>
    public bool HandleKey(KeyEventArgs args) {
        if (!IsEnabled.AsT || !IsFocused.AsT || args.Up)
            return false;

        var text       = _text.Value ?? string.Empty;
        var cursorPos  = Math.Clamp(_cursorPosition.Value, 0, text.Length);
        var isReadOnly = IsReadOnly.AsT;
        var isCtrl     = (args.Modifiers & (KeyModifiers.LEFT_CTRL | KeyModifiers.RIGHT_CTRL)) != 0;

        switch (args.Key) {
            case KeyCode.BACKSPACE:
                if (isReadOnly)
                    return true;

                if (cursorPos > 0) {
                    var newText = text.Remove(cursorPos - 1, 1);
                    _cursorPosition.Value = cursorPos - 1;
                    _text.Value           = newText;
                    ResetBlink();
                    OnTextChanged?.Invoke(newText);
                }

                return true;

            case KeyCode.DELETE:
                if (isReadOnly)
                    return true;

                if (cursorPos < text.Length) {
                    var newText = text.Remove(cursorPos, 1);
                    _text.Value = newText;
                    ResetBlink();
                    OnTextChanged?.Invoke(newText);
                }

                return true;

            case KeyCode.ARROW_LEFT:
                if (isCtrl) {
                    var pos = cursorPos;

                    while (pos > 0 && char.IsWhiteSpace(text[pos - 1]))
                        pos--;

                    while (pos > 0 && !char.IsWhiteSpace(text[pos - 1]))
                        pos--;

                    _cursorPosition.Value = pos;
                }
                else {
                    _cursorPosition.Value = Math.Max(0, cursorPos - 1);
                }

                ResetBlink();

                return true;

            case KeyCode.ARROW_RIGHT:
                if (isCtrl) {
                    var pos = cursorPos;

                    while (pos < text.Length && !char.IsWhiteSpace(text[pos]))
                        pos++;

                    while (pos < text.Length && char.IsWhiteSpace(text[pos]))
                        pos++;

                    _cursorPosition.Value = pos;
                }
                else {
                    _cursorPosition.Value = Math.Min(text.Length, cursorPos + 1);
                }

                ResetBlink();

                return true;

            case KeyCode.HOME:
                _cursorPosition.Value = 0;
                ResetBlink();

                return true;

            case KeyCode.END:
                _cursorPosition.Value = text.Length;
                ResetBlink();

                return true;

            case KeyCode.ENTER:
                OnSubmit?.Invoke(text);

                return true;

            case KeyCode.ESCAPE:
                Blur();

                return true;

            case KeyCode.TAB:
                // Permit tab to propagate for focus switching
                return false;

            default:
                var isAlt = (args.Modifiers & (KeyModifiers.LEFT_ALT | KeyModifiers.RIGHT_ALT)) != 0;

                if (!isAlt && !isCtrl && !char.IsControl(args.Char) && args.Char != '\0') {
                    if (isReadOnly)
                        return false;

                    var maxLen = MaxLength.AsT;

                    if (maxLen.HasValue && text.Length >= maxLen.Value)
                        return true;

                    var newText = text.Insert(cursorPos, args.Char.ToString());
                    _cursorPosition.Value = cursorPos + 1;
                    _text.Value           = newText;
                    ResetBlink();
                    OnTextChanged?.Invoke(newText);

                    return true;
                }

                return false;
        }
    }

    /// <inheritdoc />
    public void Tick(TimeSpan delta) {
        if (!IsEnabled.AsT || !IsFocused.AsT) {
            _cursorVisible = false;
            _blinkTimer    = TimeSpan.Zero;

            return;
        }

        _blinkTimer += delta;

        if (_blinkTimer >= CursorBlinkRate) {
            _cursorVisible = !_cursorVisible;
            _blinkTimer    = TimeSpan.Zero;
        }
    }

    /// <inheritdoc />
    public Size2D Measure(LayoutContext context) {
        var style          = Style.AsT ?? TextInputStyle.Default;
        var padding        = (Padding.AsT ?? style.Padding).Resolve(context, true);
        var margin         = Margin.AsT.Resolve(context, true);
        var borderStyle    = BorderStyle.AsT                        ?? style.BorderStyle;
        var borderOverhead = borderStyle?.GetBorderBox(Size2D.Zero) ?? Size2D.Zero;

        var text        = _text.Value     ?? string.Empty;
        var placeholder = Placeholder.AsT ?? string.Empty;
        var contentLen  = Math.Max(text.Length, placeholder.Length);

        var naturalW = Math.Max(10, contentLen) + padding.Horizontal + borderOverhead.X + margin.Horizontal;
        var naturalH = 1                        + padding.Vertical   + borderOverhead.Y + margin.Vertical;

        var naturalSize = new Size2D(naturalW, naturalH);
        var sizing      = Sizing.AsT;

        return sizing != default ? sizing.ToSize(context, naturalSize, false) : naturalSize;
    }

    /// <inheritdoc />
    public void Render(RenderContext context, Size2D parent) {
        var style         = Style.AsT ?? TextInputStyle.Default;
        var layoutContext = new LayoutContext(parent, context.Size);
        var actualParent  = parent;
        var sizing        = Sizing.AsT;

        if (sizing != default)
            actualParent = sizing.ToSize(layoutContext, parent, false);

        var margin       = Margin.AsT.Resolve(layoutContext);
        var borderStyle  = BorderStyle.AsT ?? style.BorderStyle;
        var borderOrigin = new Point2D(margin.Left, margin.Top);

        var borderSize = new Size2D(
            Math.Max(0, actualParent.X - margin.Horizontal),
            Math.Max(0, actualParent.Y - margin.Vertical)
        );

        var isEnabled = IsEnabled.AsT;
        var isFocused = isEnabled && IsFocused.AsT;

        var normalStyle   = NormalStyle.AsT   ?? style.NormalStyle;
        var focusedStyle  = FocusedStyle.AsT  ?? style.FocusedStyle;
        var disabledStyle = DisabledStyle.AsT ?? style.DisabledStyle;

        var currentStyle = !isEnabled
            ? disabledStyle ?? normalStyle
            : isFocused
                ? focusedStyle ?? normalStyle
                : normalStyle;

        var background = Background.AsT ?? style.Background;

        if (currentStyle is { BColor.IsDefault: true } && !background.HasValue)
            currentStyle = currentStyle with { BColor = NKColor.Inherit };

        // 1. Draw border
        if (borderStyle != null && borderSize is { X: > 0, Y: > 0 }) {
            using var _ = context.PushStyle(currentStyle);

            borderStyle.Draw(
                new Rect2D(context.Origin + borderOrigin, borderSize),
                context.Canvas,
                context.ZIndex
            );
        }

        // 2. Content box & Background
        var contentBox  = borderStyle?.GetContentBox(borderSize) ?? new Rect2D(Point2D.Zero, borderSize);
        var contentSize = new Size2D(contentBox.SizeX, contentBox.SizeY);

        var effectiveBg = isFocused && FocusedBackground.AsT.HasValue
            ? FocusedBackground.AsT
            : background ??
            (isFocused && currentStyle.BColor is { IsDefault: false, IsInherit: false }
                ? currentStyle.BColor
                : null);

        if (effectiveBg.HasValue && contentSize is { X: > 0, Y: > 0 })
            context.Canvas.DrawRect(
                new AnsiChar(' ', new NKStyle(NKColor.Inherit, effectiveBg.Value)),
                contentBox + (context.Origin + borderOrigin),
                context.ZIndex
            );

        // 3. Resolve inner content dimensions
        var padding = (Padding.AsT ?? style.Padding).Resolve(new LayoutContext(contentSize, context.Size));
        var innerW  = Math.Max(0, contentSize.X - padding.Horizontal);
        var innerH  = Math.Max(0, contentSize.Y - padding.Vertical);

        var innerOrigin = context.Origin + borderOrigin + contentBox.Lower + padding.Offset;

        // Register mouse hit target covering the entire input box
        if (borderSize is { X: > 0, Y: > 0 }) {
            var inputElement = this;
            var textRef      = _text;
            var cursorRef    = _cursorPosition;

            void ProcessPointerFocus(ElementMouseEventArgs e) {
                if (!inputElement.IsEnabled.AsT)
                    return;

                var isAlreadyFocused = inputElement.IsFocused.AsT;

                if (!isAlreadyFocused) {
                    if (!inputElement.AutoFocusOnClick.AsT)
                        return;

                    inputElement.Focus();
                }

                var localInnerX = e.LocalPosition.X - (contentBox.LowerX + padding.Left);
                var targetIndex = Math.Clamp(inputElement._scrollOffset + localInnerX, 0, (textRef.Value ?? string.Empty).Length);
                cursorRef.Value = targetIndex;
                inputElement.ResetBlink();
            }

            context.RegisterHitTarget(
                this,
                new Rect2D(borderOrigin, borderSize),
                HitTestBehavior.OPAQUE,
                onMouseDown: e => ProcessPointerFocus(e),
                onClick: e => {
                    ProcessPointerFocus(e);
                    inputElement.OnClick?.Invoke(e);
                }
            );

            // Optional outside click dismissal to blur when active
            if (isFocused && BlurOnClickOutside.AsT)
                using (context.PushGlobal())
                using (context.PushZIndex(Math.Max(0, context.ZIndex - 1))) {
                    context.RegisterHitTarget(
                        "TextInput_Backdrop",
                        new Rect2D(0, 0, context.CanvasWidth, context.CanvasHeight),
                        HitTestBehavior.TRANSLUCENT,
                        onMouseDown: _ => inputElement.Blur(),
                        onClick: _ => inputElement.Blur()
                    );
                }
        }

        if (innerW <= 0 || innerH <= 0)
            return;

        var text      = _text.Value ?? string.Empty;
        var cursorPos = Math.Clamp(_cursorPosition.Value, 0, text.Length);

        // 4. Viewport horizontal scroll offset calculation
        if (cursorPos < _scrollOffset)
            _scrollOffset = cursorPos;
        else if (cursorPos >= _scrollOffset + innerW)
            _scrollOffset = cursorPos - innerW + 1;

        _scrollOffset = Math.Clamp(_scrollOffset, 0, Math.Max(0, text.Length - innerW + 1));

        var drawY           = innerOrigin.Y + (innerH - 1) / 2;
        var activeTextStyle = currentStyle;

        using var clipScope = context.PushClip(new Rect2D(innerOrigin - context.Origin, new Size2D(innerW, innerH)));

        // 5. Render Placeholder or Text Content
        if (text.Length == 0) {
            var placeholder = Placeholder.AsT;

            if (!string.IsNullOrEmpty(placeholder)) {
                var pStyle = PlaceholderStyle.AsT ?? style.PlaceholderStyle ?? activeTextStyle;

                if (pStyle is { BColor.IsDefault: true } && !background.HasValue)
                    pStyle = pStyle with { BColor = NKColor.Inherit };

                var pSpan = placeholder.AsSpan();
                var pLen  = Math.Min(pSpan.Length, innerW);

                for (var x = 0; x < pLen; x++) {
                    if (isFocused && _cursorVisible && x == 0)
                        continue;

                    context.Canvas.Draw(new AnsiChar(pSpan[x], pStyle), innerOrigin.X + x, drawY, context.ZIndex);
                }
            }
        }
        else {
            var isPassword = IsPassword.AsT;
            var maskChar   = MaskChar.AsT;

            for (var x = 0; x < innerW; x++) {
                var charIndex = _scrollOffset + x;

                if (charIndex >= text.Length)
                    break;

                var c            = isPassword ? maskChar : text[charIndex];
                var isCursorHere = isFocused && _cursorVisible && charIndex == cursorPos;

                var cellStyle = isCursorHere
                    ? CursorStyle.AsT ?? style.CursorStyle ?? ResolveDefaultCursorStyle(activeTextStyle)
                    : activeTextStyle;

                context.Canvas.Draw(new AnsiChar(c, cellStyle), innerOrigin.X + x, drawY, context.ZIndex);
            }
        }

        // 6. Render Cursor at end of text (or at 0 when text is empty)
        if (isFocused && _cursorVisible) {
            var cursorCol = cursorPos - _scrollOffset;

            if (cursorCol >= 0 && cursorCol < innerW && cursorPos >= text.Length) {
                var cStyle     = CursorStyle.AsT ?? style.CursorStyle ?? ResolveDefaultCursorStyle(activeTextStyle);
                var cursorChar = CursorChar.AsT != ' ' ? CursorChar.AsT : style.CursorChar;
                context.Canvas.Draw(new AnsiChar(cursorChar, cStyle), innerOrigin.X + cursorCol, drawY, context.ZIndex);
            }
        }
    }

    private void ResetBlink() {
        _cursorVisible = true;
        _blinkTimer    = TimeSpan.Zero;
    }

    private static NKStyle ResolveDefaultCursorStyle(NKStyle baseStyle) {
        var fg = baseStyle.FColor;
        var bg = baseStyle.BColor;

        var cursorFg = bg.IsDefault || bg == NKColor.Inherit ? NKColor.Black : bg;
        var cursorBg = fg.IsDefault || fg == NKColor.Inherit ? NKColor.White : fg;

        return new NKStyle(cursorFg, cursorBg, baseStyle.Styles | NKTextStyles.NEGATIVE);
    }
}