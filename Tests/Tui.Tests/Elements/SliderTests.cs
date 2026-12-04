// NeoKolors.Test
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

public class SliderTests {

    [Fact]
    public void Slider_DefaultsAndClamping_InitializesCorrectly() {
        var slider = new Slider(50.0, 0.0, 100.0, 5.0);

        Assert.Equal(50.0,                         slider.Value.AsT);
        Assert.Equal(0.0,                          slider.Min.AsT);
        Assert.Equal(100.0,                        slider.Max.AsT);
        Assert.Equal(5.0,                          slider.Step.AsT);
        Assert.Equal(SliderOrientation.HORIZONTAL, slider.Orientation.AsT);
        Assert.False(slider.IsFocused.AsT);
        Assert.True(slider.IsEnabled.AsT);
        Assert.False(slider.IsReadOnly.AsT);

        // Clamped at construction
        var clampedLow = new Slider(-10.0, 0.0, 100.0);
        Assert.Equal(0.0, clampedLow.Value.AsT);

        var clampedHigh = new Slider(120.0, 0.0, 100.0);
        Assert.Equal(100.0, clampedHigh.Value.AsT);
    }

    [Fact]
    public void Slider_StepUpAndStepDown_SnapsToStep() {
        var     slider      = new Slider(20.0, 0.0, 50.0, 5.0);
        double? lastChanged = null;
        slider.OnValueChanged = v => lastChanged = v;

        slider.StepUp();
        Assert.Equal(25.0, slider.Value.AsT);
        Assert.Equal(25.0, lastChanged);

        slider.StepDown();
        Assert.Equal(20.0, slider.Value.AsT);
        Assert.Equal(20.0, lastChanged);

        // Setting a non-step value snaps to nearest step
        slider.SetValue(23.0);
        Assert.Equal(25.0, slider.Value.AsT);

        slider.SetValue(22.0);
        Assert.Equal(20.0, slider.Value.AsT);
    }

    [Fact]
    public void Slider_LargeStep_UsesConfiguredOrStepMultiplier() {
        var slider = new Slider(10.0, 0.0, 100.0, 1.0) {
            LargeStep = 20.0
        };

        slider.StepUp(10.0);
        Assert.Equal(30.0, slider.Value.AsT);

        slider.StepDown(10.0);
        Assert.Equal(10.0, slider.Value.AsT);
    }

    [Fact]
    public void Slider_HandleKey_ArrowAndPageKeys() {
        var slider = new Slider(50.0, 0.0, 100.0, 2.0);
        slider.Focus();
        Assert.True(slider.IsFocused.AsT);

        // Right arrow steps up
        var handledRight = slider.HandleKey(new KeyEventArgs(KeyCode.ARROW_RIGHT, KeyModifiers.NONE, '\0'));
        Assert.True(handledRight);
        Assert.Equal(52.0, slider.Value.AsT);

        // Left arrow steps down
        var handledLeft = slider.HandleKey(new KeyEventArgs(KeyCode.ARROW_LEFT, KeyModifiers.NONE, '\0'));
        Assert.True(handledLeft);
        Assert.Equal(50.0, slider.Value.AsT);

        // Up arrow steps up
        var handledUp = slider.HandleKey(new KeyEventArgs(KeyCode.ARROW_UP, KeyModifiers.NONE, '\0'));
        Assert.True(handledUp);
        Assert.Equal(52.0, slider.Value.AsT);

        // Down arrow steps down
        var handledDown = slider.HandleKey(new KeyEventArgs(KeyCode.ARROW_DOWN, KeyModifiers.NONE, '\0'));
        Assert.True(handledDown);
        Assert.Equal(50.0, slider.Value.AsT);

        // Page Up steps by 10 * step = 20
        var handledPgUp = slider.HandleKey(new KeyEventArgs(KeyCode.PAGE_UP, KeyModifiers.NONE, '\0'));
        Assert.True(handledPgUp);
        Assert.Equal(70.0, slider.Value.AsT);

        // Page Down steps by 20
        var handledPgDn = slider.HandleKey(new KeyEventArgs(KeyCode.PAGE_DOWN, KeyModifiers.NONE, '\0'));
        Assert.True(handledPgDn);
        Assert.Equal(50.0, slider.Value.AsT);

        // Home sets to min
        var handledHome = slider.HandleKey(new KeyEventArgs(KeyCode.HOME, KeyModifiers.NONE, '\0'));
        Assert.True(handledHome);
        Assert.Equal(0.0, slider.Value.AsT);

        // End sets to max
        var handledEnd = slider.HandleKey(new KeyEventArgs(KeyCode.END, KeyModifiers.NONE, '\0'));
        Assert.True(handledEnd);
        Assert.Equal(100.0, slider.Value.AsT);
    }

    [Fact]
    public void Slider_MouseInteraction_HorizontalTrackClickAndDrag() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var slider = new Slider(
            0.0,
            0.0,
            100.0,
            1.0,
            trackLength: 21,
            style: SliderStyle.Default with { ShowValue = false }
        );

        using var canvas        = new NKCharCanvas(25, 3);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        slider.Render(renderContext, new Size2D(21, 1));
        hitMap.Commit();

        // Track is 21 cells wide: 0..20.
        // Midpoint at col 10: 10 / 20 = 0.5 -> 50.0
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(10, 0), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(10, 0), true,  false));
        Assert.Equal(50.0, slider.Value.AsT);

        // Click at col 0 -> min = 0.0
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(0, 0), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(0, 0), true,  false));
        Assert.Equal(0.0, slider.Value.AsT);

        // Click at col 20 -> max = 100.0
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(20, 0), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(20, 0), true,  false));
        Assert.Equal(100.0, slider.Value.AsT);
    }

    [Fact]
    public void Slider_MouseInteraction_ScrollWheel() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var slider = new Slider(50.0, 0.0, 100.0, 5.0, trackLength: 20);

        using var canvas        = new NKCharCanvas(30, 3);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        slider.Render(renderContext, new Size2D(30, 1));
        hitMap.Commit();

        // Scroll wheel up -> steps up
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.WHEEL_UP, KeyModifiers.NONE, new Point2D(10, 0), false, false));
        Assert.Equal(55.0, slider.Value.AsT);

        // Scroll wheel down -> steps down
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.WHEEL_DOWN, KeyModifiers.NONE, new Point2D(10, 0), false, false));
        Assert.Equal(50.0, slider.Value.AsT);
    }

    [Fact]
    public void Slider_VerticalOrientation_ClickAndDrag() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var slider = new Slider(
            0.0,
            0.0,
            100.0,
            1.0,
            orientation: SliderOrientation.VERTICAL,
            trackLength: 11,
            style: SliderStyle.Default with { ShowValue = false }
        );

        using var canvas        = new NKCharCanvas(5, 15);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        slider.Render(renderContext, new Size2D(1, 11));
        hitMap.Commit();

        // In vertical slider, bottom (row 10) = min (0.0), top (row 0) = max (100.0).
        // Click at row 10 (bottom) -> 0.0
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(0, 10), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(0, 10), true,  false));
        Assert.Equal(0.0, slider.Value.AsT);

        // Click at row 0 (top) -> 100.0
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(0, 0), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(0, 0), true,  false));
        Assert.Equal(100.0, slider.Value.AsT);

        // Click at row 5 (middle) -> 50.0
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(0, 5), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(0, 5), true,  false));
        Assert.Equal(50.0, slider.Value.AsT);
    }

    [Fact]
    public void Slider_AutoFocusOnClick_FocusesOnCanvasClick() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var slider = new Slider(50.0, autoFocusOnClick: true);
        Assert.False(slider.IsFocused.AsT);

        using var canvas        = new NKCharCanvas(30, 3);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        slider.Render(renderContext, new Size2D(30, 1));
        hitMap.Commit();

        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(5, 0), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(5, 0), true,  false));

        Assert.True(slider.IsFocused.AsT);
    }

    [Fact]
    public void Slider_BlurOnClickOutside_BlursOnOutsideClick() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var slider = new Slider(50.0, blurOnClickOutside: true);
        slider.Focus();
        Assert.True(slider.IsFocused.AsT);

        using var canvas        = new NKCharCanvas(30, 10);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        slider.Render(renderContext, new Size2D(30, 1));
        hitMap.Commit();

        // Click outside at (10, 5)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(10, 5), false, false));

        Assert.False(slider.IsFocused.AsT);
    }

    [Fact]
    public void Slider_DisabledAndReadOnly_PreventsChanges() {
        var disabledSlider = new Slider(50.0) {
            IsEnabled = false
        };

        disabledSlider.Focus();
        Assert.False(disabledSlider.IsFocused.AsT);

        disabledSlider.StepUp();
        Assert.Equal(50.0, disabledSlider.Value.AsT);

        var roSlider = new Slider(50.0) {
            IsReadOnly = true
        };

        roSlider.Focus();
        Assert.True(roSlider.IsFocused.AsT);

        roSlider.StepUp();
        Assert.Equal(50.0, roSlider.Value.AsT);

        var handled = roSlider.HandleKey(new KeyEventArgs(KeyCode.ARROW_RIGHT, KeyModifiers.NONE, '\0'));
        Assert.False(handled);
    }

    [Fact]
    public void SliderStyle_Presets_RendersWithoutErrors() {
        var       hitMap        = new HitMap();
        using var canvas        = new NKCharCanvas(30, 3);
        var       renderContext = new RenderContext(canvas, hitMap);

        var styles = new[] {
            SliderStyle.Default,
            SliderStyle.Blocks,
            SliderStyle.Minimal,
            SliderStyle.Dots
        };

        foreach (var style in styles) {
            var slider = new Slider(42.0, style: style);
            hitMap.Clear();
            slider.Render(renderContext, new Size2D(30, 1));
            hitMap.Commit();
        }
    }
}