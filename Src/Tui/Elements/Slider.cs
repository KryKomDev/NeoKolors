// NeoKolors
// Copyright (c) 2026 KryKom

using System.Globalization;
using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     A visual track-based slider element allowing continuous or stepped value adjustment
///     via mouse dragging, clicking, keyboard arrow navigation, and mouse scroll wheel.
/// </summary>
public class Slider : IFocusableElement {

    private readonly Signal<double> _value;
    private readonly Signal<bool>   _isFocused;
    private          bool           _isPressed = false;

    /// <summary>
    ///     Gets the reactive numeric value of the slider.
    /// </summary>
    public Bindable<double> Value {
        get => _value;
        init => _value = value.Value as Signal<double> ?? new Signal<double>(value.AsT);
    }

    /// <summary>
    ///     Gets or sets the minimum value. Default is <c>0.0</c>.
    /// </summary>
    public Bindable<double> Min { get; init; } = 0.0;

    /// <summary>
    ///     Gets or sets the maximum value. Default is <c>100.0</c>.
    /// </summary>
    public Bindable<double> Max { get; init; } = 100.0;

    /// <summary>
    ///     Gets or sets the step resolution. Default is <c>1.0</c>.
    /// </summary>
    public Bindable<double> Step { get; init; } = 1.0;

    /// <summary>
    ///     Gets or sets the large step amount for Page Up / Page Down. Defaults to
    ///     <c>Step * 10</c>.
    /// </summary>
    public Bindable<double?> LargeStep { get; init; } = default;

    /// <summary>
    ///     Gets or sets the track orientation. Default is
    ///     <see cref="SliderOrientation.HORIZONTAL" />.
    /// </summary>
    public Bindable<SliderOrientation> Orientation { get; init; } = SliderOrientation.HORIZONTAL;

    /// <summary>
    ///     Gets or sets an explicit length in character cells for the slider track.
    ///     If null, the track fills the available parent space.
    /// </summary>
    public Bindable<int?> TrackLength { get; init; } = default;

    /// <summary>
    ///     Gets or sets the visual style configuration for the slider.
    /// </summary>
    public Bindable<SliderStyle> Style { get; init; } = SliderStyle.Default;

    /// <summary>
    ///     Gets or sets whether the slider accepts user interaction. Default is <c>true</c>.
    /// </summary>
    public Bindable<bool> IsEnabled { get; init; } = true;

    /// <summary>
    ///     Gets or sets whether the slider is read-only. Default is <c>false</c>.
    /// </summary>
    public Bindable<bool> IsReadOnly { get; init; } = false;

    /// <summary>
    ///     Gets or sets whether clicking the track automatically focuses the slider. Default is
    ///     <c>true</c>.
    /// </summary>
    public Bindable<bool> AutoFocusOnClick { get; init; } = true;

    /// <summary>
    ///     Gets or sets whether clicking outside automatically blurs the slider. Default is
    ///     <c>false</c>.
    /// </summary>
    public Bindable<bool> BlurOnClickOutside { get; init; } = false;

    /// <summary>
    ///     Gets the reactive focus state of the slider.
    /// </summary>
    public Bindable<bool> IsFocused {
        get => _isFocused;
        init => _isFocused = value.Value as Signal<bool> ?? new Signal<bool>(value.AsT);
    }

    /// <inheritdoc />
    public bool HasFocus => _isFocused.Value;

    /// <summary>
    ///     Gets or sets the margin surrounding the slider element.
    /// </summary>
    public Bindable<Spacing> Margin { get; init; } = default;

    /// <summary>
    ///     Gets or sets sizing constraints applied to the slider.
    /// </summary>
    public Bindable<Sizing> Sizing { get; init; } = default;

    /// <summary>Gets the current value as a rounded 32-bit integer.</summary>
    public int IntValue => (int)Math.Round(_value.Value);

    /// <summary>Gets the current value as a single-precision float.</summary>
    public float FloatValue => (float)_value.Value;

    /// <summary>Callback invoked whenever the numeric value changes.</summary>
    public Action<double>? OnValueChanged { get; set; } = default;

    /// <summary>Callback invoked when Enter is pressed.</summary>
    public Action<double>? OnSubmit { get; set; } = default;

    /// <summary>Callback invoked whenever the focus state changes.</summary>
    public Action<bool>? OnFocusChanged { get; set; } = default;

    /// <summary>
    ///     Initializes a new instance of the <see cref="Slider" /> class.
    /// </summary>
    public Slider(
        double            value              = 0.0,
        double            min                = 0.0,
        double            max                = 100.0,
        double            step               = 1.0,
        double?           largeStep          = null,
        SliderStyle?      style              = null,
        SliderOrientation orientation        = SliderOrientation.HORIZONTAL,
        int?              trackLength        = null,
        Action<double>?   onValueChanged     = null,
        Action<double>?   onSubmit           = null,
        Action<bool>?     onFocusChanged     = null,
        Bindable<bool>?   isFocused          = null,
        Bindable<bool>?   autoFocusOnClick   = null,
        Bindable<bool>?   blurOnClickOutside = null
    ) {
        var clampedVal = Math.Clamp(value, min, max);
        _value = new Signal<double>(clampedVal);

        _isFocused = isFocused.HasValue
            ? isFocused.Value.Value as Signal<bool> ?? new Signal<bool>(isFocused.Value.AsT)
            : new Signal<bool>(false);

        Min  = min;
        Max  = max;
        Step = step;

        if (largeStep.HasValue)
            LargeStep = largeStep.Value;

        if (style != null)
            Style = style;

        Orientation = orientation;

        if (trackLength.HasValue)
            TrackLength = trackLength.Value;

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
    }

    /// <inheritdoc />
    public void Focus() {
        if (!IsEnabled.AsT)
            return;

        if (!_isFocused.Value) {
            _isFocused.Value = true;
            OnFocusChanged?.Invoke(true);
        }
    }

    /// <inheritdoc />
    public void Blur() {
        if (_isFocused.Value) {
            _isFocused.Value = false;
            _isPressed       = false;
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
    ///     Sets the numeric value, enforcing clamping to [Min, Max] and snapping to Step
    ///     resolution.
    /// </summary>
    public void SetValue(double val) {
        var min  = Min.AsT;
        var max  = Max.AsT;
        var step = Step.AsT;

        var clamped = Math.Clamp(val, min, max);

        if (step > 0.0) {
            var steps = Math.Round((clamped - min) / step);
            clamped = Math.Clamp(min + steps * step, min, max);
        }

        if (Math.Abs(_value.Value - clamped) > double.Epsilon) {
            _value.Value = clamped;
            OnValueChanged?.Invoke(clamped);
        }
    }

    /// <inheritdoc />
    public bool HandleKey(KeyEventArgs args) {
        if (!IsEnabled.AsT || !IsFocused.AsT || args.Up)
            return false;

        if (IsReadOnly.AsT)
            return false;

        switch (args.Key) {
            case KeyCode.ARROW_LEFT or KeyCode.ARROW_DOWN:
                StepDown();

                return true;

            case KeyCode.ARROW_RIGHT or KeyCode.ARROW_UP:
                StepUp();

                return true;

            case KeyCode.PAGE_DOWN:
                StepDown(10.0);

                return true;

            case KeyCode.PAGE_UP:
                StepUp(10.0);

                return true;

            case KeyCode.HOME:
                SetValue(Min.AsT);

                return true;

            case KeyCode.END:
                SetValue(Max.AsT);

                return true;

            case KeyCode.ENTER:
                OnSubmit?.Invoke(_value.Value);

                return true;

            case KeyCode.ESCAPE:
                Blur();

                return true;

            default: return false;
        }
    }

    /// <inheritdoc />
    public Size2D Measure(LayoutContext context) {
        var sliderStyle = Style.AsT ?? SliderStyle.Default;
        var margin      = Margin.AsT.Resolve(context, true);
        var orientation = Orientation.AsT;

        if (orientation == SliderOrientation.HORIZONTAL) {
            var valueLabelLen = sliderStyle.ShowValue
                ? FormatValue(sliderStyle, _value.Value).Length + 1
                : 0;

            var trackLen = TrackLength.AsT ?? Math.Max(10, Math.Min(30, context.Parent.X - valueLabelLen - margin.Horizontal));
            var totalW   = Math.Max(5,                     trackLen + valueLabelLen) + margin.Horizontal;
            var totalH   = 1                                                         + margin.Vertical;

            var naturalSize = new Size2D(totalW, totalH);
            var sizing      = Sizing.AsT;

            return sizing != default ? sizing.ToSize(context, naturalSize, false) : naturalSize;
        }
        else {
            var trackLen      = TrackLength.AsT ?? Math.Max(5, Math.Min(15, context.Parent.Y - margin.Vertical));
            var valueLabelLen = sliderStyle.ShowValue ? FormatValue(sliderStyle, _value.Value).Length : 1;

            var totalW = Math.Max(1, valueLabelLen) + margin.Horizontal;
            var totalH = trackLen                   + (sliderStyle.ShowValue ? 1 : 0) + margin.Vertical;

            var naturalSize = new Size2D(totalW, totalH);
            var sizing      = Sizing.AsT;

            return sizing != default ? sizing.ToSize(context, naturalSize, false) : naturalSize;
        }
    }

    /// <inheritdoc />
    public void Render(RenderContext context, Size2D parent) {
        var sliderStyle   = Style.AsT ?? SliderStyle.Default;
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

        var min      = Min.AsT;
        var max      = Max.AsT;
        var range    = Math.Max(double.Epsilon, max - min);
        var fraction = Math.Clamp((_value.Value - min) / range, 0.0, 1.0);

        var orientation = Orientation.AsT;
        var sliderElem  = this;

        if (orientation == SliderOrientation.HORIZONTAL) {
            var valueText = sliderStyle.ShowValue ? " " + FormatValue(sliderStyle, _value.Value) : "";
            var valueW    = valueText.Length;
            var trackLen  = TrackLength.AsT ?? Math.Max(3, availW - valueW);
            var drawY     = origin.Y + (availH - 1) / 2;

            var thumbPos = (int)Math.Round(fraction * Math.Max(0, trackLen - 1));

            // 1. Draw filled portion
            for (var x = 0; x < thumbPos; x++)
                context.Canvas.Draw(new AnsiChar(sliderStyle.FilledChar, sliderStyle.FilledStyle), origin.X + x, drawY, context.ZIndex);

            // 2. Draw thumb
            if (thumbPos >= 0 && thumbPos < trackLen) {
                var thumbStyle = isFocused ? sliderStyle.FocusedThumbStyle : sliderStyle.ThumbStyle;
                context.Canvas.Draw(new AnsiChar(sliderStyle.ThumbChar, thumbStyle), origin.X + thumbPos, drawY, context.ZIndex);
            }

            // 3. Draw remaining empty track
            for (var x = thumbPos                                                                         + 1; x < trackLen; x++)
                context.Canvas.Draw(new AnsiChar(sliderStyle.TrackChar, sliderStyle.TrackStyle), origin.X + x, drawY, context.ZIndex);

            // 4. Draw value label
            if (valueW > 0 && origin.X + trackLen < origin.X + availW)
                context.Canvas.Draw(new AnsiString(valueText, sliderStyle.ValueStyle), origin.X + trackLen, drawY, context.ZIndex);

            // Register track hit target
            void ProcessHorizontalPointer(ElementMouseEventArgs e) {
                if (!sliderElem.IsEnabled.AsT || sliderElem.IsReadOnly.AsT)
                    return;

                if (sliderElem is { HasFocus: false, AutoFocusOnClick.AsT: true })
                    sliderElem.Focus();

                var localX = Math.Clamp(e.LocalPosition.X, 0, Math.Max(0, trackLen - 1));
                var frac   = (double)localX / Math.Max(1, trackLen - 1);
                sliderElem.SetValue(min + frac * range);
            }

            context.RegisterHitTarget(
                this,
                new Rect2D(origin - context.Origin, new Size2D(availW, availH)),
                HitTestBehavior.OPAQUE,
                onMouseDown: e => {
                    sliderElem._isPressed = true;
                    ProcessHorizontalPointer(e);
                },
                onMouseUp: _ => sliderElem._isPressed = false,
                onMouseMove: e => {
                    if (sliderElem._isPressed)
                        ProcessHorizontalPointer(e);
                },
                onClick: ProcessHorizontalPointer,
                onScroll: args => {
                    if (args.IsWheelUp) {
                        sliderElem.StepUp();
                        args.Handled = true;
                    }
                    else if (args.IsWheelDown) {
                        sliderElem.StepDown();
                        args.Handled = true;
                    }
                }
            );
        }
        else {
            // VERTICAL orientation (bottom = min, top = max)
            var trackH             = TrackLength.AsT ?? Math.Max(3, availH - (sliderStyle.ShowValue ? 1 : 0));
            var thumbPosFromBottom = (int)Math.Round(fraction * Math.Max(0, trackH - 1));
            var thumbY             = origin.Y + trackH - 1 - thumbPosFromBottom;

            // Draw track
            for (var y = 0; y < trackH; y++) {
                var currentY = origin.Y + y;

                if (currentY == thumbY) {
                    var thumbStyle = isFocused ? sliderStyle.FocusedThumbStyle : sliderStyle.ThumbStyle;
                    context.Canvas.Draw(new AnsiChar(sliderStyle.ThumbChar, thumbStyle), origin.X, currentY, context.ZIndex);
                }
                else if (currentY > thumbY) {
                    context.Canvas.Draw(new AnsiChar(sliderStyle.FilledChar, sliderStyle.FilledStyle), origin.X, currentY, context.ZIndex);
                }
                else {
                    context.Canvas.Draw(new AnsiChar(sliderStyle.TrackChar, sliderStyle.TrackStyle), origin.X, currentY, context.ZIndex);
                }
            }

            if (sliderStyle.ShowValue) {
                var valStr = FormatValue(sliderStyle, _value.Value);
                context.Canvas.Draw(new AnsiString(valStr, sliderStyle.ValueStyle), origin.X, origin.Y + trackH, context.ZIndex);
            }

            void ProcessVerticalPointer(ElementMouseEventArgs e) {
                if (!sliderElem.IsEnabled.AsT || sliderElem.IsReadOnly.AsT)
                    return;

                if (sliderElem is { HasFocus: false, AutoFocusOnClick.AsT: true })
                    sliderElem.Focus();

                var localY     = Math.Clamp(e.LocalPosition.Y, 0, Math.Max(0, trackH - 1));
                var fromBottom = trackH - 1 - localY;
                var frac       = (double)fromBottom / Math.Max(1, trackH - 1);
                sliderElem.SetValue(min + frac * range);
            }

            context.RegisterHitTarget(
                this,
                new Rect2D(origin - context.Origin, new Size2D(availW, availH)),
                HitTestBehavior.OPAQUE,
                onMouseDown: e => {
                    sliderElem._isPressed = true;
                    ProcessVerticalPointer(e);
                },
                onMouseUp: _ => sliderElem._isPressed = false,
                onMouseMove: e => {
                    if (sliderElem._isPressed)
                        ProcessVerticalPointer(e);
                },
                onClick: ProcessVerticalPointer,
                onScroll: args => {
                    if (args.IsWheelUp) {
                        sliderElem.StepUp();
                        args.Handled = true;
                    }
                    else if (args.IsWheelDown) {
                        sliderElem.StepDown();
                        args.Handled = true;
                    }
                }
            );
        }

        // Outside blur backdrop
        if (isFocused && BlurOnClickOutside.AsT)
            using (context.PushGlobal())
            using (context.PushZIndex(Math.Max(0, context.ZIndex - 1))) {
                context.RegisterHitTarget(
                    "Slider_Backdrop",
                    new Rect2D(0, 0, context.CanvasWidth, context.CanvasHeight),
                    HitTestBehavior.TRANSLUCENT,
                    onMouseDown: _ => sliderElem.Blur(),
                    onClick: _ => sliderElem.Blur()
                );
            }
    }

    private static string FormatValue(SliderStyle style, double val) {
        var fmt = style.ValueFormat ?? "{0:G}";

        return string.Format(CultureInfo.InvariantCulture, fmt, val);
    }
}