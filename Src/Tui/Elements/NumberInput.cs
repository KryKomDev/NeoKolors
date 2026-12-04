// NeoKolors
// Copyright (c) 2026 KryKom

using System.Globalization;
using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     An interactive numeric input element supporting direct text typing, bounds clamping,
///     arrow key stepping, mouse scroll wheel adjustments, and configurable spin buttons.
/// </summary>
public class NumberInput : IFocusableElement, ITickableElement {

    private readonly Signal<double> _value;
    private readonly Signal<bool>   _isFocused;

    private string   _editBuffer;
    private double   _committedValue;
    private bool     _isEditingText  = false;
    private int      _cursorPosition = 0;
    private int      _scrollOffset   = 0;
    private bool     _cursorVisible  = true;
    private TimeSpan _blinkTimer     = TimeSpan.Zero;

    private readonly Signal<bool> _decHovered = new(false);
    private readonly Signal<bool> _decPressed = new(false);
    private readonly Signal<bool> _incHovered = new(false);
    private readonly Signal<bool> _incPressed = new(false);

    private readonly object _decTarget    = new();
    private readonly object _incTarget    = new();
    private readonly object _scrollTarget = new();

    /// <summary>
    ///     Gets the reactive numeric value of the input field.
    /// </summary>
    public Bindable<double> Value {
        get => _value;
        init => _value = value.Value as Signal<double> ?? new Signal<double>(value.AsT);
    }

    /// <summary>
    ///     Gets or sets the minimum allowable value, or <c>null</c> for unbounded.
    /// </summary>
    public Bindable<double?> Min { get; init; } = default;

    /// <summary>
    ///     Gets or sets the maximum allowable value, or <c>null</c> for unbounded.
    /// </summary>
    public Bindable<double?> Max { get; init; } = default;

    /// <summary>
    ///     Gets or sets the step increment per arrow key tick or button press. Default is
    ///     <c>1.0</c>.
    /// </summary>
    public Bindable<double> Step { get; init; }

    /// <summary>
    ///     Gets or sets the large step increment for Page Up / Page Down. Defaults to
    ///     <c>Step * 10</c>.
    /// </summary>
    public Bindable<double?> LargeStep { get; init; } = default;

    /// <summary>
    ///     Gets or sets the number of decimal places to format and clamp to. Default is <c>0</c>
    ///     (integer mode).
    /// </summary>
    public Bindable<int> DecimalPlaces { get; init; }

    /// <summary>
    ///     Gets or sets whether floating-point decimal inputs and separators are permitted.
    /// </summary>
    public Bindable<bool> AllowDecimals { get; init; }

    /// <summary>
    ///     Gets or sets whether negative numbers are permitted.
    /// </summary>
    public Bindable<bool> AllowNegative { get; init; }

    /// <summary>
    ///     Gets or sets whether values wrap around when incrementing past Max or decrementing
    ///     below Min.
    ///     Default is <c>false</c>.
    /// </summary>
    public Bindable<bool> WrapAround { get; init; } = false;

    /// <summary>
    ///     Gets or sets an optional text prefix rendered before the number (e.g. <c>"$"</c> or
    ///     <c>"#"</c>).
    /// </summary>
    public Bindable<string?> Prefix { get; init; } = default;

    /// <summary>
    ///     Gets or sets an optional text suffix rendered after the number (e.g. <c>" px"</c> or
    ///     <c>"%"</c>).
    /// </summary>
    public Bindable<string?> Suffix { get; init; } = default;

    /// <summary>
    ///     Gets or sets an optional custom string format (e.g. <c>"F2"</c>, <c>"N0"</c>).
    /// </summary>
    public Bindable<string?> Format { get; init; } = default;

    /// <summary>
    ///     Gets or sets the visual style configuration for this numeric input.
    /// </summary>
    public Bindable<NumberInputStyle> Style { get; init; } = NumberInputStyle.Default;

    /// <summary>
    ///     Gets or sets whether the input is enabled. Default is <c>true</c>.
    /// </summary>
    public Bindable<bool> IsEnabled { get; init; } = true;

    /// <summary>
    ///     Gets or sets whether the input is read-only. Default is <c>false</c>.
    /// </summary>
    public Bindable<bool> IsReadOnly { get; init; } = false;

    /// <summary>
    ///     Gets or sets whether clicking focuses the element automatically when inactive. Default
    ///     is <c>true</c>.
    /// </summary>
    public Bindable<bool> AutoFocusOnClick { get; init; } = true;

    /// <summary>
    ///     Gets or sets whether clicking outside automatically blurs this element. Default is
    ///     <c>false</c>.
    /// </summary>
    public Bindable<bool> BlurOnClickOutside { get; init; } = false;

    /// <summary>
    ///     Gets the reactive focus state of the input field.
    /// </summary>
    public Bindable<bool> IsFocused {
        get => _isFocused;
        init => _isFocused = value.Value as Signal<bool> ?? new Signal<bool>(value.AsT);
    }

    /// <inheritdoc />
    public bool HasFocus => _isFocused.Value;

    /// <summary>
    ///     Gets or sets the margin surrounding the numeric input element.
    /// </summary>
    public Bindable<Spacing> Margin { get; init; } = default;

    /// <summary>
    ///     Gets or sets sizing constraints applied to the element.
    /// </summary>
    public Bindable<Sizing> Sizing { get; init; } = default;

    /// <summary>Gets the current value as a rounded 32-bit integer.</summary>
    public int IntValue => (int)Math.Round(_value.Value);

    /// <summary>Gets the current value as a rounded 64-bit integer.</summary>
    public long LongValue => (long)Math.Round(_value.Value);

    /// <summary>Gets the current value as a single-precision float.</summary>
    public float FloatValue => (float)_value.Value;

    /// <summary>Gets the current value as a double-precision float.</summary>
    public double DoubleValue => _value.Value;

    /// <summary>Callback invoked whenever the numeric value changes.</summary>
    public Action<double>? OnValueChanged { get; set; } = default;

    /// <summary>Callback invoked when Enter is pressed.</summary>
    public Action<double>? OnSubmit { get; set; } = default;

    /// <summary>Callback invoked whenever the focus state changes.</summary>
    public Action<bool>? OnFocusChanged { get; set; } = default;

    /// <summary>
    ///     Initializes a new instance of the <see cref="NumberInput" /> class.
    /// </summary>
    public NumberInput(
        double            value              = 0.0,
        double?           min                = null,
        double?           max                = null,
        double            step               = 1.0,
        int               decimalPlaces      = 0,
        NumberInputStyle? style              = null,
        string?           prefix             = null,
        string?           suffix             = null,
        string?           format             = null,
        Action<double>?   onValueChanged     = null,
        Action<double>?   onSubmit           = null,
        Action<bool>?     onFocusChanged     = null,
        Bindable<bool>?   isFocused          = null,
        Bindable<bool>?   autoFocusOnClick   = null,
        Bindable<bool>?   blurOnClickOutside = null
    ) {
        var clampedVal = value;

        if (clampedVal < min)
            clampedVal = min.Value;

        if (clampedVal > max)
            clampedVal = max.Value;

        if (decimalPlaces >= 0)
            clampedVal = Math.Round(clampedVal, decimalPlaces, MidpointRounding.AwayFromZero);

        _value = new Signal<double>(clampedVal);

        _isFocused = isFocused.HasValue
            ? isFocused.Value.Value as Signal<bool> ?? new Signal<bool>(isFocused.Value.AsT)
            : new Signal<bool>(false);

        if (min.HasValue)
            Min = min.Value;

        if (max.HasValue)
            Max = max.Value;

        Step          = step;
        DecimalPlaces = decimalPlaces;
        AllowDecimals = decimalPlaces > 0;
        AllowNegative = !min.HasValue || min.Value < 0;

        if (style != null)
            Style = style;

        if (prefix != null)
            Prefix = prefix;

        if (suffix != null)
            Suffix = suffix;

        if (format != null)
            Format = format;

        if (onValueChanged != null)
            OnValueChanged = onValueChanged;

        if (onSubmit != null)
            OnSubmit = onSubmit;

        if (onFocusChanged != null)
            OnFocusChanged = onFocusChanged;

        if (autoFocusOnClick.HasValue)
            AutoFocusOnClick = autoFocusOnClick.Value;

        if (blurOnClickOutside.HasValue)
            BlurOnClickOutside = blurOnClickOutside.Value;

        _committedValue = clampedVal;
        _editBuffer     = FormatNumber(clampedVal);
        _cursorPosition = _editBuffer.Length;
    }

    /// <inheritdoc />
    public void Focus() {
        if (!IsEnabled.AsT)
            return;

        if (!_isFocused.Value) {
            _isFocused.Value = true;
            _isEditingText   = false;
            _editBuffer      = FormatNumber(_value.Value);
            _cursorPosition  = _editBuffer.Length;
            ResetBlink();
            OnFocusChanged?.Invoke(true);
        }
    }

    /// <inheritdoc />
    public void Blur() {
        if (_isFocused.Value) {
            if (_isEditingText)
                CommitText();

            _isFocused.Value = false;
            _isEditingText   = false;
            _cursorVisible   = false;
            _blinkTimer      = TimeSpan.Zero;
            OnFocusChanged?.Invoke(false);
        }
    }

    /// <summary>
    ///     Increments the value by the step amount, optionally scaled by a multiplier.
    /// </summary>
    public void StepUp(double multiplier = 1.0) {
        if (!IsEnabled.AsT || IsReadOnly.AsT)
            return;

        var delta = (multiplier > 1.0 ? LargeStep.AsT ?? Step.AsT * 10.0 : Step.AsT) * (multiplier > 1.0 ? 1.0 : multiplier);
        SetValue(_value.Value + delta);
    }

    /// <summary>
    ///     Decrements the value by the step amount, optionally scaled by a multiplier.
    /// </summary>
    public void StepDown(double multiplier = 1.0) {
        if (!IsEnabled.AsT || IsReadOnly.AsT)
            return;

        var delta = (multiplier > 1.0 ? LargeStep.AsT ?? Step.AsT * 10.0 : Step.AsT) * (multiplier > 1.0 ? 1.0 : multiplier);
        SetValue(_value.Value - delta);
    }

    /// <summary>
    ///     Sets the numeric value, enforcing min/max clamping, decimal precision, and firing
    ///     change callbacks.
    /// </summary>
    public void SetValue(double val) {
        var min  = Min.AsT;
        var max  = Max.AsT;
        var wrap = WrapAround.AsT;

        double clamped;

        if (wrap && min.HasValue && max.HasValue && max.Value > min.Value) {
            var step = Step.AsT > 0 ? Step.AsT : 1.0;

            if (val > max.Value) {
                var overflow = val - max.Value - step;
                clamped = min.Value + (overflow >= 0 ? overflow % (max.Value - min.Value + step) : 0);
            }
            else if (val < min.Value) {
                var underflow = min.Value - val - step;
                clamped = max.Value - (underflow >= 0 ? underflow % (max.Value - min.Value + step) : 0);
            }
            else {
                clamped = val;
            }
        }
        else {
            clamped = val;

            if (clamped < min)
                clamped = min.Value;

            if (clamped > max)
                clamped = max.Value;
        }

        var decimals = DecimalPlaces.AsT;

        if (decimals >= 0)
            clamped = Math.Round(clamped, decimals, MidpointRounding.AwayFromZero);

        _value.Value    = clamped;
        _committedValue = clamped;
        _editBuffer     = FormatNumber(clamped);
        _cursorPosition = Math.Clamp(_cursorPosition, 0, _editBuffer.Length);
        _isEditingText  = false;
        ResetBlink();
        OnValueChanged?.Invoke(clamped);
    }

    /// <inheritdoc />
    public bool HandleKey(KeyEventArgs args) {
        if (!IsEnabled.AsT || !IsFocused.AsT || args.Up)
            return false;

        var isReadOnly = IsReadOnly.AsT;

        if (isReadOnly && args.Key is KeyCode.ARROW_UP or KeyCode.ARROW_DOWN or KeyCode.PAGE_UP or KeyCode.PAGE_DOWN or KeyCode.HOME or KeyCode.END)
            return false;

        switch (args.Key) {
            case KeyCode.ARROW_UP:
                StepUp();

                return true;

            case KeyCode.ARROW_DOWN:
                StepDown();

                return true;

            case KeyCode.PAGE_UP:
                StepUp(10.0);

                return true;

            case KeyCode.PAGE_DOWN:
                StepDown(10.0);

                return true;

            case KeyCode.HOME:
                if (Min.AsT.HasValue) {
                    SetValue(Min.AsT.Value);

                    return true;
                }

                return false;

            case KeyCode.END:
                if (Max.AsT.HasValue) {
                    SetValue(Max.AsT.Value);

                    return true;
                }

                return false;

            case KeyCode.ENTER:
                if (_isEditingText)
                    CommitText();

                OnSubmit?.Invoke(_value.Value);

                return true;

            case KeyCode.ESCAPE:
                if (_isEditingText) {
                    _isEditingText = false;
                    SetValue(_committedValue);
                    _editBuffer     = FormatNumber(_committedValue);
                    _cursorPosition = _editBuffer.Length;
                    ResetBlink();
                }
                else {
                    Blur();
                }

                return true;

            case KeyCode.BACKSPACE:
                if (isReadOnly)
                    return true;

                if (!_isEditingText) {
                    _isEditingText  = true;
                    _cursorPosition = _editBuffer.Length;
                }

                if (_cursorPosition > 0 && _editBuffer.Length > 0) {
                    _editBuffer = _editBuffer.Remove(_cursorPosition - 1, 1);
                    _cursorPosition--;
                    ResetBlink();
                    TryPreviewBuffer();
                }

                return true;

            case KeyCode.DELETE:
                if (isReadOnly)
                    return true;

                if (!_isEditingText) {
                    _isEditingText  = true;
                    _cursorPosition = 0;
                }

                if (_cursorPosition < _editBuffer.Length) {
                    _editBuffer = _editBuffer.Remove(_cursorPosition, 1);
                    ResetBlink();
                    TryPreviewBuffer();
                }

                return true;

            case KeyCode.ARROW_LEFT:
                if (!_isEditingText) {
                    _isEditingText  = true;
                    _cursorPosition = _editBuffer.Length;
                }

                _cursorPosition = Math.Max(0, _cursorPosition - 1);
                ResetBlink();

                return true;

            case KeyCode.ARROW_RIGHT:
                if (!_isEditingText) {
                    _isEditingText  = true;
                    _cursorPosition = _editBuffer.Length;
                }

                _cursorPosition = Math.Min(_editBuffer.Length, _cursorPosition + 1);
                ResetBlink();

                return true;

            default:
                if (isReadOnly)
                    return false;

                var ch = args.Char;

                // Handle sign toggling
                if (ch == '-' && AllowNegative.AsT) {
                    if (!_isEditingText) {
                        _committedValue = _value.Value;
                        _isEditingText  = true;
                        _cursorPosition = _editBuffer.Length;
                    }

                    if (_editBuffer.StartsWith('-')) {
                        _editBuffer     = _editBuffer[1..];
                        _cursorPosition = Math.Max(0, _cursorPosition - 1);
                    }
                    else {
                        _editBuffer = "-" + _editBuffer;
                        _cursorPosition++;
                    }

                    ResetBlink();
                    TryPreviewBuffer();

                    return true;
                }

                // Handle decimal point
                if (ch is '.' or ',' && AllowDecimals.AsT) {
                    if (!_isEditingText) {
                        _committedValue = _value.Value;
                        _isEditingText  = true;
                        _editBuffer     = "0.";
                        _cursorPosition = 2;
                        ResetBlink();
                        TryPreviewBuffer();

                        return true;
                    }

                    if (!_editBuffer.Contains('.') && !_editBuffer.Contains(',')) {
                        _editBuffer = _editBuffer.Insert(_cursorPosition, ".");
                        _cursorPosition++;
                        ResetBlink();
                    }

                    return true;
                }

                // Handle numeric digits
                if (char.IsDigit(ch)) {
                    if (!_isEditingText) {
                        _committedValue = _value.Value;
                        _isEditingText  = true;
                        _editBuffer     = "";
                        _cursorPosition = 0;
                    }

                    _editBuffer = _editBuffer.Insert(_cursorPosition, ch.ToString());
                    _cursorPosition++;
                    ResetBlink();
                    TryPreviewBuffer();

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

        var blinkRate = Style.AsT?.InputStyle?.CursorBlinkRate ?? TimeSpan.FromMilliseconds(530);
        _blinkTimer += delta;

        if (_blinkTimer >= blinkRate) {
            _cursorVisible = !_cursorVisible;
            _blinkTimer    = TimeSpan.Zero;
        }
    }

    /// <inheritdoc />
    public Size2D Measure(LayoutContext context) {
        var numStyle   = Style.AsT           ?? NumberInputStyle.Default;
        var inputStyle = numStyle.InputStyle ?? TextInputStyle.Default;

        var padding        = inputStyle.Padding.Resolve(context, true);
        var margin         = Margin.AsT.Resolve(context, true);
        var borderOverhead = inputStyle.BorderStyle?.GetBorderBox(Size2D.Zero) ?? Size2D.Zero;

        var displayText = _isEditingText ? _editBuffer : FormatNumber(_value.Value);
        var prefix      = Prefix.AsT ?? "";
        var suffix      = Suffix.AsT ?? "";
        var textLen     = displayText.Length + prefix.Length + suffix.Length;

        var inputW = Math.Max(6, textLen) + padding.Horizontal + borderOverhead.X;
        var inputH = 1                    + padding.Vertical   + borderOverhead.Y;

        var totalW = inputW;
        var totalH = inputH;

        if (numStyle.SpinButtons == NumberSpinMode.SPLIT) {
            var decW = (numStyle.DecrementText ?? " - ").Length + numStyle.ButtonPadding.Resolve(context).Horizontal;
            var incW = (numStyle.IncrementText ?? " + ").Length + numStyle.ButtonPadding.Resolve(context).Horizontal;
            totalW += decW + incW + numStyle.Gap * 2;
        }
        else if (numStyle.SpinButtons == NumberSpinMode.INLINE) {
            var btnW = Math.Max((numStyle.DecrementText ?? "▼").Length, (numStyle.IncrementText ?? "▲").Length);
            totalW += btnW + numStyle.Gap;
        }

        totalW += margin.Horizontal;
        totalH += margin.Vertical;

        var naturalSize = new Size2D(totalW, totalH);
        var sizing      = Sizing.AsT;

        return sizing != default ? sizing.ToSize(context, naturalSize, false) : naturalSize;
    }

    /// <inheritdoc />
    public void Render(RenderContext context, Size2D parent) {
        var numStyle   = Style.AsT           ?? NumberInputStyle.Default;
        var inputStyle = numStyle.InputStyle ?? TextInputStyle.Default;

        var layoutContext = new LayoutContext(parent, context.Size);
        var actualParent  = parent;
        var sizing        = Sizing.AsT;

        if (sizing != default)
            actualParent = sizing.ToSize(layoutContext, parent, false);

        var margin = Margin.AsT.Resolve(layoutContext);
        var availW = Math.Max(0, actualParent.X - margin.Horizontal);
        var availH = Math.Max(0, actualParent.Y - margin.Vertical);

        if (availW <= 0 || availH <= 0)
            return;

        var isEnabled = IsEnabled.AsT;
        var isFocused = isEnabled && IsFocused.AsT;
        var origin    = context.Origin + new Point2D(margin.Left, margin.Top);

        var decText  = numStyle.DecrementText ?? " - ";
        var incText  = numStyle.IncrementText ?? " + ";
        var spinMode = numStyle.SpinButtons;

        var decW = spinMode == NumberSpinMode.SPLIT ? decText.Length + numStyle.ButtonPadding.Resolve(layoutContext).Horizontal : 0;
        var incW = spinMode == NumberSpinMode.SPLIT ? incText.Length + numStyle.ButtonPadding.Resolve(layoutContext).Horizontal : 0;

        var inlineW = spinMode == NumberSpinMode.INLINE
            ? availH >= 2 ? Math.Max(incText.Length, decText.Length) : incText.Length + decText.Length
            : 0;

        var gap = numStyle.Gap;

        var inputW = spinMode switch {
            NumberSpinMode.SPLIT  => Math.Max(4, availW - (decW    + incW + gap * 2)),
            NumberSpinMode.INLINE => Math.Max(4, availW - (inlineW + gap)),
            _                     => availW
        };

        var inputH = availH;
        var drawY  = origin.Y + (inputH - 1) / 2;

        // Register mouse wheel scroll over the entire component area
        context.RegisterHitTarget(
            _scrollTarget,
            new Rect2D(origin - context.Origin, new Size2D(availW, availH)),
            HitTestBehavior.TRANSLUCENT,
            onScroll: args => {
                if (args.IsWheelUp) {
                    StepUp();
                    args.Handled = true;
                }
                else if (args.IsWheelDown) {
                    StepDown();
                    args.Handled = true;
                }
            }
        );

        // 1. Render Decrement Button if SPLIT
        if (spinMode == NumberSpinMode.SPLIT && decW > 0) {
            var decBtnOrigin = origin;
            var decBtnSize   = new Size2D(decW, inputH);

            var decStyle = !isEnabled
                ? numStyle.ButtonDisabledStyle
                : _decPressed.Value
                    ? numStyle.ButtonPressedStyle
                    : _decHovered.Value
                        ? numStyle.ButtonHoverStyle
                        : numStyle.ButtonNormalStyle;

            context.Canvas.Draw(new AnsiString(decText, decStyle), decBtnOrigin.X, drawY, context.ZIndex);

            context.RegisterHitTarget(
                _decTarget,
                new Rect2D(decBtnOrigin - context.Origin, decBtnSize),
                HitTestBehavior.OPAQUE,
                isHovered: _decHovered,
                isPressed: _decPressed,
                onClick: _ => StepDown()
            );
        }

        // 2. Render Central Input Box
        var inputOriginX = spinMode == NumberSpinMode.SPLIT ? origin.X + decW + gap : origin.X;
        var inputOrigin  = new Point2D(inputOriginX, origin.Y);
        var inputSize    = new Size2D(inputW, inputH);

        var borderStyle   = inputStyle.BorderStyle;
        var normalStyle   = inputStyle.NormalStyle;
        var focusedStyle  = inputStyle.FocusedStyle;
        var disabledStyle = inputStyle.DisabledStyle;

        var currentBoxStyle = !isEnabled
            ? disabledStyle ?? normalStyle
            : isFocused
                ? focusedStyle ?? normalStyle
                : normalStyle;

        var background = inputStyle.Background;

        if (currentBoxStyle is { BColor.IsDefault: true } && !background.HasValue)
            currentBoxStyle = currentBoxStyle with { BColor = NKColor.Inherit };

        if (borderStyle != null && inputSize is { X: > 0, Y: > 0 }) {
            using var _ = context.PushStyle(currentBoxStyle);
            borderStyle.Draw(new Rect2D(inputOrigin, inputSize), context.Canvas, context.ZIndex);
        }

        var contentBox  = borderStyle?.GetContentBox(inputSize) ?? new Rect2D(Point2D.Zero, inputSize);
        var contentSize = new Size2D(contentBox.SizeX, contentBox.SizeY);

        var effectiveBg = isFocused && focusedStyle is { BColor: { IsDefault: false, IsInherit: false } }
            ? focusedStyle.Value.BColor
            : background;

        if (effectiveBg.HasValue && contentSize is { X: > 0, Y: > 0 })
            context.Canvas.DrawRect(
                new AnsiChar(' ', new NKStyle(NKColor.Inherit, effectiveBg.Value)),
                contentBox + inputOrigin,
                context.ZIndex
            );

        var padding     = inputStyle.Padding.Resolve(new LayoutContext(contentSize, context.Size));
        var innerW      = Math.Max(0, contentSize.X - padding.Horizontal);
        var innerH      = Math.Max(0, contentSize.Y - padding.Vertical);
        var innerOrigin = inputOrigin + contentBox.Lower + padding.Offset;

        // Register hit target for input box (focuses and places cursor)
        var inputElem = this;

        void ProcessInputPointerFocus(ElementMouseEventArgs e) {
            if (!inputElem.IsEnabled.AsT)
                return;

            if (!inputElem.HasFocus) {
                if (!inputElem.AutoFocusOnClick.AsT)
                    return;

                inputElem.Focus();
            }

            var localX    = e.LocalPosition.X - (contentBox.LowerX + padding.Left);
            var text      = inputElem._isEditingText ? inputElem._editBuffer : inputElem.FormatNumber(inputElem._value.Value);
            var prefixLen = (inputElem.Prefix.AsT ?? "").Length;
            inputElem._cursorPosition = Math.Clamp(inputElem._scrollOffset + localX - prefixLen, 0, text.Length);
            inputElem.ResetBlink();
        }

        context.RegisterHitTarget(
            this,
            new Rect2D(inputOrigin - context.Origin, inputSize),
            HitTestBehavior.OPAQUE,
            onMouseDown: ProcessInputPointerFocus,
            onClick: ProcessInputPointerFocus,
            onScroll: args => {
                if (args.IsWheelUp) {
                    StepUp();
                    args.Handled = true;
                }
                else if (args.IsWheelDown) {
                    StepDown();
                    args.Handled = true;
                }
            }
        );

        // Outside blur backdrop
        if (isFocused && BlurOnClickOutside.AsT)
            using (context.PushGlobal())
            using (context.PushZIndex(Math.Max(0, context.ZIndex - 1))) {
                context.RegisterHitTarget(
                    "NumberInput_Backdrop",
                    new Rect2D(0, 0, context.CanvasWidth, context.CanvasHeight),
                    HitTestBehavior.TRANSLUCENT,
                    onMouseDown: _ => inputElem.Blur(),
                    onClick: _ => inputElem.Blur()
                );
            }

        // Render text inside input box
        if (innerW > 0 && innerH > 0) {
            var rawText  = _isEditingText ? _editBuffer : FormatNumber(_value.Value);
            var prefix   = Prefix.AsT ?? "";
            var suffix   = Suffix.AsT ?? "";
            var fullText = prefix + rawText + suffix;

            var cursorCol = prefix.Length + Math.Clamp(_cursorPosition, 0, rawText.Length);

            // Viewport horizontal scrolling
            if (cursorCol < _scrollOffset)
                _scrollOffset = cursorCol;
            else if (cursorCol >= _scrollOffset + innerW)
                _scrollOffset = cursorCol - innerW + 1;

            _scrollOffset = Math.Clamp(_scrollOffset, 0, Math.Max(0, fullText.Length - innerW + 1));

            var activeTextStyle = currentBoxStyle;
            var textDrawY       = innerOrigin.Y + (innerH - 1) / 2;

            using var clipScope = context.PushClip(new Rect2D(innerOrigin - context.Origin, new Size2D(innerW, innerH)));

            for (var x = 0; x < innerW; x++) {
                var charIndex = _scrollOffset + x;

                if (charIndex >= fullText.Length)
                    break;

                var isCursorHere = isFocused && _cursorVisible && charIndex == cursorCol;

                var cellStyle = isCursorHere
                    ? inputStyle.CursorStyle ?? ResolveCursorStyle(activeTextStyle)
                    : activeTextStyle;

                context.Canvas.Draw(new AnsiChar(fullText[charIndex], cellStyle), innerOrigin.X + x, textDrawY, context.ZIndex);
            }

            // Draw cursor at end of full text if needed
            if (isFocused && _cursorVisible && cursorCol >= fullText.Length) {
                var cCol = cursorCol - _scrollOffset;

                if (cCol >= 0 && cCol < innerW) {
                    var cStyle = inputStyle.CursorStyle ?? ResolveCursorStyle(activeTextStyle);
                    context.Canvas.Draw(new AnsiChar(inputStyle.CursorChar, cStyle), innerOrigin.X + cCol, textDrawY, context.ZIndex);
                }
            }
        }

        // 3. Render Increment Button if SPLIT
        if (spinMode == NumberSpinMode.SPLIT && incW > 0) {
            var incBtnOriginX = inputOriginX + inputW + gap;
            var incBtnOrigin  = new Point2D(incBtnOriginX, origin.Y);
            var incBtnSize    = new Size2D(incW, inputH);

            var incStyle = !isEnabled
                ? numStyle.ButtonDisabledStyle
                : _incPressed.Value
                    ? numStyle.ButtonPressedStyle
                    : _incHovered.Value
                        ? numStyle.ButtonHoverStyle
                        : numStyle.ButtonNormalStyle;

            context.Canvas.Draw(new AnsiString(incText, incStyle), incBtnOrigin.X, drawY, context.ZIndex);

            context.RegisterHitTarget(
                _incTarget,
                new Rect2D(incBtnOrigin - context.Origin, incBtnSize),
                HitTestBehavior.OPAQUE,
                isHovered: _incHovered,
                isPressed: _incPressed,
                onClick: _ => StepUp()
            );
        }
        else if (spinMode == NumberSpinMode.INLINE && inlineW > 0) {
            var btnOriginX = inputOriginX + inputW + gap;

            var incStyle = !isEnabled
                ? numStyle.ButtonDisabledStyle
                : _incPressed.Value
                    ? numStyle.ButtonPressedStyle
                    : _incHovered.Value
                        ? numStyle.ButtonHoverStyle
                        : numStyle.ButtonNormalStyle;

            var decStyle = !isEnabled
                ? numStyle.ButtonDisabledStyle
                : _decPressed.Value
                    ? numStyle.ButtonPressedStyle
                    : _decHovered.Value
                        ? numStyle.ButtonHoverStyle
                        : numStyle.ButtonNormalStyle;

            if (inputH >= 2) {
                var incY = origin.Y;
                var decY = origin.Y + inputH - 1;

                context.Canvas.Draw(new AnsiString(incText, incStyle), btnOriginX, incY, context.ZIndex);
                context.Canvas.Draw(new AnsiString(decText, decStyle), btnOriginX, decY, context.ZIndex);

                context.RegisterHitTarget(
                    _incTarget,
                    new Rect2D(new Point2D(btnOriginX - context.Origin.X, incY - context.Origin.Y), new Size2D(inlineW, 1)),
                    HitTestBehavior.OPAQUE,
                    isHovered: _incHovered,
                    isPressed: _incPressed,
                    onClick: _ => StepUp()
                );

                context.RegisterHitTarget(
                    _decTarget,
                    new Rect2D(new Point2D(btnOriginX - context.Origin.X, decY - context.Origin.Y), new Size2D(inlineW, 1)),
                    HitTestBehavior.OPAQUE,
                    isHovered: _decHovered,
                    isPressed: _decPressed,
                    onClick: _ => StepDown()
                );
            }
            else {
                context.Canvas.Draw(new AnsiString(incText, incStyle), btnOriginX,                  drawY, context.ZIndex);
                context.Canvas.Draw(new AnsiString(decText, decStyle), btnOriginX + incText.Length, drawY, context.ZIndex);

                context.RegisterHitTarget(
                    _incTarget,
                    new Rect2D(new Point2D(btnOriginX - context.Origin.X, drawY - context.Origin.Y), new Size2D(incText.Length, 1)),
                    HitTestBehavior.OPAQUE,
                    isHovered: _incHovered,
                    isPressed: _incPressed,
                    onClick: _ => StepUp()
                );

                context.RegisterHitTarget(
                    _decTarget,
                    new Rect2D(new Point2D(btnOriginX + incText.Length - context.Origin.X, drawY - context.Origin.Y), new Size2D(decText.Length, 1)),
                    HitTestBehavior.OPAQUE,
                    isHovered: _decHovered,
                    isPressed: _decPressed,
                    onClick: _ => StepDown()
                );
            }
        }
    }

    private string FormatNumber(double val) {
        var fmt = Format.AsT;

        if (!string.IsNullOrEmpty(fmt))
            return val.ToString(fmt, CultureInfo.InvariantCulture);

        var decimals = DecimalPlaces.AsT;

        if (decimals > 0)
            return val.ToString($"F{decimals}", CultureInfo.InvariantCulture);

        return ((long)Math.Round(val)).ToString(CultureInfo.InvariantCulture);
    }

    private void TryPreviewBuffer() {
        if (double.TryParse(_editBuffer, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)) {
            var min = Min.AsT;
            var max = Max.AsT;

            if (parsed < min)
                parsed = min.Value;

            if (parsed > max)
                parsed = max.Value;

            _value.Value = parsed;
            OnValueChanged?.Invoke(parsed);
        }
    }

    private void CommitText() {
        if (double.TryParse(_editBuffer, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
            SetValue(parsed);
        else
            _editBuffer = FormatNumber(_committedValue);

        _isEditingText = false;
    }

    private void ResetBlink() {
        _cursorVisible = true;
        _blinkTimer    = TimeSpan.Zero;
    }

    private static NKStyle ResolveCursorStyle(NKStyle baseStyle) {
        var fg = baseStyle.FColor;
        var bg = baseStyle.BColor;

        var cursorFg = bg.IsDefault || bg == NKColor.Inherit ? NKColor.Black : bg;
        var cursorBg = fg.IsDefault || fg == NKColor.Inherit ? NKColor.White : fg;

        return new NKStyle(cursorFg, cursorBg, baseStyle.Styles | NKTextStyles.NEGATIVE);
    }
}