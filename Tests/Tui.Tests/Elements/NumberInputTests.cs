// NeoKolors.Test
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

public class NumberInputTests {

    [Fact]
    public void NumberInput_DefaultsAndClamping_InitializesCorrectly() {
        var input = new NumberInput(50.0, 10.0, 100.0, 5.0);

        Assert.Equal(50.0,  input.Value.AsT);
        Assert.Equal(50,    input.IntValue);
        Assert.Equal(50.0f, input.FloatValue);
        Assert.Equal(50.0,  input.DoubleValue);
        Assert.Equal(10.0,  input.Min.AsT);
        Assert.Equal(100.0, input.Max.AsT);
        Assert.Equal(5.0,   input.Step.AsT);
        Assert.False(input.IsFocused.AsT);
        Assert.True(input.IsEnabled.AsT);
        Assert.False(input.IsReadOnly.AsT);

        // Clamped at construction
        var clampedInput = new NumberInput(5.0, 10.0, 100.0);
        Assert.Equal(10.0, clampedInput.Value.AsT);

        var clampedHigh = new NumberInput(150.0, 10.0, 100.0);
        Assert.Equal(100.0, clampedHigh.Value.AsT);
    }

    [Fact]
    public void NumberInput_StepUpAndStepDown_IncrementsAndDecrementsValue() {
        var     input       = new NumberInput(10.0, 0.0, 20.0, 2.0);
        double? lastChanged = null;
        input.OnValueChanged = v => lastChanged = v;

        input.StepUp();
        Assert.Equal(12.0, input.Value.AsT);
        Assert.Equal(12.0, lastChanged);

        input.StepDown();
        Assert.Equal(10.0, input.Value.AsT);
        Assert.Equal(10.0, lastChanged);

        // Test clamping at bounds
        input.SetValue(20.0);
        input.StepUp();
        Assert.Equal(20.0, input.Value.AsT);

        input.SetValue(0.0);
        input.StepDown();
        Assert.Equal(0.0, input.Value.AsT);
    }

    [Fact]
    public void NumberInput_LargeStep_UsesConfiguredOrStepMultiplier() {
        var input = new NumberInput(10.0, 0.0, 100.0, 1.0) {
            LargeStep = 15.0
        };

        input.StepUp(10.0);
        Assert.Equal(25.0, input.Value.AsT);

        input.StepDown(10.0);
        Assert.Equal(10.0, input.Value.AsT);
    }

    [Fact]
    public void NumberInput_WrapAround_WrapsWhenExceedingBounds() {
        var input = new NumberInput(10.0, 0.0, 10.0, 1.0) {
            WrapAround = true
        };

        input.StepUp();
        Assert.Equal(0.0, input.Value.AsT);

        input.StepDown();
        Assert.Equal(10.0, input.Value.AsT);
    }

    [Fact]
    public void NumberInput_HandleKey_ArrowNavigationAndPageUpDown() {
        var input = new NumberInput(5.0, 0.0, 50.0, 1.0);
        input.Focus();
        Assert.True(input.IsFocused.AsT);

        // Up arrow increments
        var handledUp = input.HandleKey(new KeyEventArgs(KeyCode.ARROW_UP, KeyModifiers.NONE, '\0'));
        Assert.True(handledUp);
        Assert.Equal(6.0, input.Value.AsT);

        // Down arrow decrements
        var handledDown = input.HandleKey(new KeyEventArgs(KeyCode.ARROW_DOWN, KeyModifiers.NONE, '\0'));
        Assert.True(handledDown);
        Assert.Equal(5.0, input.Value.AsT);

        // Page Up increments by 10
        var handledPgUp = input.HandleKey(new KeyEventArgs(KeyCode.PAGE_UP, KeyModifiers.NONE, '\0'));
        Assert.True(handledPgUp);
        Assert.Equal(15.0, input.Value.AsT);

        // Page Down decrements by 10
        var handledPgDn = input.HandleKey(new KeyEventArgs(KeyCode.PAGE_DOWN, KeyModifiers.NONE, '\0'));
        Assert.True(handledPgDn);
        Assert.Equal(5.0, input.Value.AsT);

        // Home sets to min
        var handledHome = input.HandleKey(new KeyEventArgs(KeyCode.HOME, KeyModifiers.NONE, '\0'));
        Assert.True(handledHome);
        Assert.Equal(0.0, input.Value.AsT);

        // End sets to max
        var handledEnd = input.HandleKey(new KeyEventArgs(KeyCode.END, KeyModifiers.NONE, '\0'));
        Assert.True(handledEnd);
        Assert.Equal(50.0, input.Value.AsT);
    }

    [Fact]
    public void NumberInput_HandleKey_TypingAndEditing() {
        var     input          = new NumberInput(0.0, 0.0, 100.0, 1.0);
        double? submittedValue = null;
        input.OnSubmit = v => submittedValue = v;

        input.Focus();

        // Type '4' then '2'
        var handled4 = input.HandleKey(new KeyEventArgs(KeyCode.D4, KeyModifiers.NONE, '4'));
        var handled2 = input.HandleKey(new KeyEventArgs(KeyCode.D2, KeyModifiers.NONE, '2'));

        Assert.True(handled4);
        Assert.True(handled2);
        Assert.Equal(42.0, input.Value.AsT);

        // Backspace removes '2'
        var handledBs = input.HandleKey(new KeyEventArgs(KeyCode.BACKSPACE, KeyModifiers.NONE, '\b'));
        Assert.True(handledBs);
        Assert.Equal(4.0, input.Value.AsT);

        // Enter submits value
        var handledEnter = input.HandleKey(new KeyEventArgs(KeyCode.ENTER, KeyModifiers.NONE, '\r'));
        Assert.True(handledEnter);
        Assert.Equal(4.0, submittedValue);

        // Escape cancels editing and resets buffer
        input.HandleKey(new KeyEventArgs(KeyCode.D9, KeyModifiers.NONE, '9'));
        var handledEsc = input.HandleKey(new KeyEventArgs(KeyCode.ESCAPE, KeyModifiers.NONE, '\u001b'));
        Assert.True(handledEsc);
        Assert.Equal(4.0, input.Value.AsT);
    }

    [Fact]
    public void NumberInput_AllowDecimalsAndNegative_EnforcesRestrictions() {
        // Integer only, positive only
        var intInput = new NumberInput(10.0, 0.0, 100.0, decimalPlaces: 0) {
            AllowNegative = false,
            AllowDecimals = false
        };

        intInput.Focus();

        // Typing '-' or '.' should be rejected
        var handledMinus = intInput.HandleKey(new KeyEventArgs(KeyCode.OEM_MINUS,  KeyModifiers.NONE, '-'));
        var handledDot   = intInput.HandleKey(new KeyEventArgs(KeyCode.OEM_PERIOD, KeyModifiers.NONE, '.'));

        Assert.False(handledMinus);
        Assert.False(handledDot);

        // Decimal input
        var decInput = new NumberInput(5.0, -50.0, 50.0, decimalPlaces: 2) {
            AllowNegative = true,
            AllowDecimals = true
        };

        decInput.Focus();

        // Typing '5', '.', '5' should result in 5.5
        var acceptedFiveA = decInput.HandleKey(new KeyEventArgs(KeyCode.D5,         KeyModifiers.NONE, '5'));
        var acceptedDot   = decInput.HandleKey(new KeyEventArgs(KeyCode.OEM_PERIOD, KeyModifiers.NONE, '.'));
        var acceptedFiveB = decInput.HandleKey(new KeyEventArgs(KeyCode.D5,         KeyModifiers.NONE, '5'));

        Assert.True(acceptedFiveA);
        Assert.True(acceptedDot);
        Assert.True(acceptedFiveB);
        Assert.Equal(5.5, decInput.Value.AsT);
    }

    [Fact]
    public void NumberInput_MouseInteraction_SplitButtonsAndScrollWheel() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var input = new NumberInput(10.0, 0.0, 20.0, 1.0, style: NumberInputStyle.Split);

        using var canvas        = new NKCharCanvas(30, 3);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        input.Render(renderContext, new Size2D(30, 3));
        hitMap.Commit();

        // Click decrement button at (1, 1)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(1, 1), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(1, 1), true,  false));
        Assert.Equal(9.0, input.Value.AsT);

        // Click increment button at right side (e.g. 28, 1)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(28, 1), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(28, 1), true,  false));
        Assert.Equal(10.0, input.Value.AsT);

        // Mouse scroll wheel up and down
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.WHEEL_UP, KeyModifiers.NONE, new Point2D(15, 1), false, false));
        Assert.Equal(11.0, input.Value.AsT);

        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.WHEEL_DOWN, KeyModifiers.NONE, new Point2D(15, 1), false, false));
        Assert.Equal(10.0, input.Value.AsT);
    }

    [Fact]
    public void NumberInput_InlineArrows_ClickAdjustsValue() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var input = new NumberInput(10.0, 0.0, 20.0, 1.0, style: NumberInputStyle.InlineArrows);

        using var canvas        = new NKCharCanvas(20, 3);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        input.Render(renderContext, new Size2D(20, 3));
        hitMap.Commit();

        // In 3-height inline mode:
        // Input box is 0..18, arrows at col 19.
        // Inc arrow at Y=0, Dec arrow at Y=2.
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(19, 0), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(19, 0), true,  false));
        Assert.Equal(11.0, input.Value.AsT);

        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(19, 2), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(19, 2), true,  false));
        Assert.Equal(10.0, input.Value.AsT);
    }

    [Fact]
    public void NumberInput_AutoFocusOnClick_FocusesOnCanvasClick() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var input = new NumberInput(25.0, autoFocusOnClick: true);
        Assert.False(input.IsFocused.AsT);

        using var canvas        = new NKCharCanvas(30, 3);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        input.Render(renderContext, new Size2D(30, 3));
        hitMap.Commit();

        // Click inside the central input area (e.g. col 10, row 1)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(10, 1), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(10, 1), true,  false));

        Assert.True(input.IsFocused.AsT);
    }

    [Fact]
    public void NumberInput_BlurOnClickOutside_BlursOnOutsideClick() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var input = new NumberInput(25.0, blurOnClickOutside: true);
        input.Focus();
        Assert.True(input.IsFocused.AsT);

        using var canvas        = new NKCharCanvas(30, 10);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        input.Render(renderContext, new Size2D(30, 3));
        hitMap.Commit();

        // Click outside (col 25, row 8)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(25, 8), false, false));

        Assert.False(input.IsFocused.AsT);
    }

    [Fact]
    public void NumberInput_DisabledOrReadOnly_PreventsModifications() {
        var input = new NumberInput(10.0) {
            IsEnabled = false
        };

        input.Focus();
        Assert.False(input.IsFocused.AsT);

        input.StepUp();
        Assert.Equal(10.0, input.Value.AsT);

        var roInput = new NumberInput(10.0) {
            IsReadOnly = true
        };

        roInput.Focus();
        Assert.True(roInput.IsFocused.AsT);

        roInput.StepUp();
        Assert.Equal(10.0, roInput.Value.AsT);

        var handled = roInput.HandleKey(new KeyEventArgs(KeyCode.D5, KeyModifiers.NONE, '5'));
        Assert.False(handled);
    }

    [Fact]
    public void NumberPicker_Subclass_FunctionsAsSplitStepper() {
        var picker = new NumberPicker(42.0, 0.0, 100.0, 1.0);

        Assert.Equal(42.0,                 picker.Value.AsT);
        Assert.Equal(NumberSpinMode.SPLIT, picker.Style.AsT.SpinButtons);

        picker.StepUp();
        Assert.Equal(43.0, picker.Value.AsT);

        picker.StepDown();
        Assert.Equal(42.0, picker.Value.AsT);
    }

    [Fact]
    public void NumberInput_HoverFromOneButtonToAnother_TogglesHover() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var input = new NumberInput(10.0, 0.0, 20.0, 1.0, style: NumberInputStyle.Split);

        using var canvas        = new NKCharCanvas(30, 3);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        input.Render(renderContext, new Size2D(30, 3));
        hitMap.Commit();

        // 1. Move to Dec button (1, 1)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.RELEASE, KeyModifiers.NONE, new Point2D(1, 1), false, true));
        hitMap.Clear();
        input.Render(renderContext, new Size2D(30, 3));
        hitMap.Commit();

        // Dec button should be hovered
        var decCell = canvas.Data[1, 1];
        Assert.Equal(input.Style.AsT.ButtonHoverStyle, decCell.Style);

        // 2. Move directly to Inc button (28, 1)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.RELEASE, KeyModifiers.NONE, new Point2D(28, 1), false, true));
        canvas.Clean();
        hitMap.Clear();
        input.Render(renderContext, new Size2D(30, 3));
        hitMap.Commit();

        var decCellAfter = canvas.Data[1, 1];
        var incCellAfter = canvas.Data[28, 1];
        Assert.Equal(input.Style.AsT.ButtonNormalStyle, decCellAfter.Style);
        Assert.Equal(input.Style.AsT.ButtonHoverStyle,  incCellAfter.Style);
    }

    [Fact]
    public void NumberInput_HoverBetweenTwoNumberInputs_TogglesHover() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var input1 = new NumberInput(10.0, style: NumberInputStyle.Split);
        var input2 = new NumberInput(20.0, style: NumberInputStyle.Split);

        var flex = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 1,
            children: new IElement[] { input1, input2 }
        );

        using var canvas        = new NKCharCanvas(30, 10);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        flex.Render(renderContext, new Size2D(30, 10));
        hitMap.Commit();

        // Hover over input1's Dec button at (1, 1)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.RELEASE, KeyModifiers.NONE, new Point2D(1, 1), false, true));
        hitMap.Clear();
        flex.Render(renderContext, new Size2D(30, 10));
        hitMap.Commit();

        var dec1 = canvas.Data[1, 1];
        Assert.Equal(input1.Style.AsT.ButtonHoverStyle, dec1.Style);

        // Hover directly over input2's Dec button at (1, 5)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.RELEASE, KeyModifiers.NONE, new Point2D(1, 5), false, true));
        canvas.Clean();
        hitMap.Clear();
        flex.Render(renderContext, new Size2D(30, 10));
        hitMap.Commit();

        var dec1After = canvas.Data[1, 1];
        var dec2After = canvas.Data[1, 5];

        // input1's Dec should be NORMAL, input2's Dec should be HOVERED!
        Assert.Equal(input1.Style.AsT.ButtonNormalStyle, dec1After.Style);
        Assert.Equal(input2.Style.AsT.ButtonHoverStyle,  dec2After.Style);
    }
}