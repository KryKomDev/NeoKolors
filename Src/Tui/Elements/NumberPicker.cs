// NeoKolors
// Copyright (c) 2026 KryKom

using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     A dedicated discrete stepper control featuring prominent decrement [ - ] and increment
///     [ + ]
///     buttons and an editable or display value in the center.
/// </summary>
public class NumberPicker : NumberInput {

    /// <summary>
    ///     Initializes a new instance of the <see cref="NumberPicker" /> class configured with
    ///     split stepper buttons.
    /// </summary>
    public NumberPicker(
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
    ) : base(
        value,
        min,
        max,
        step,
        decimalPlaces,
        style ?? NumberInputStyle.Split,
        prefix,
        suffix,
        format,
        onValueChanged,
        onSubmit,
        onFocusChanged,
        isFocused,
        autoFocusOnClick,
        blurOnClickOutside
    ) { }
}