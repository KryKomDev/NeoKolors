// NeoKolors.Test
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

public class TextInputTests {

    [Fact]
    public void TextInput_DefaultsAndMeasurement_CalculatesExpectedDimensions() {
        var input = new TextInput("Hello", "Type here...");

        Assert.Equal("Hello",        input.Text.AsT);
        Assert.Equal("Type here...", input.Placeholder.AsT);
        Assert.Equal(5,              input.CursorPosition.AsT);
        Assert.False(input.IsFocused.AsT);
        Assert.True(input.IsEnabled.AsT);
        Assert.False(input.IsReadOnly.AsT);
        Assert.False(input.IsPassword.AsT);

        var screen        = new Size2D(100, 50);
        var layoutContext = new LayoutContext(screen, screen);
        var measured      = input.Measure(layoutContext);

        // Content length = max(5, 12) = 12.
        // Min natural width = max(10, 12) = 12.
        // Padding = (0, 1) -> horiz 2, vert 0.
        // Rounded border overhead = (2, 2).
        // Margin = 0.
        // Expected width = 12 + 2 + 2 = 16.
        // Expected height = 1 + 0 + 2 = 3.
        Assert.Equal(16, measured.X);
        Assert.Equal(3,  measured.Y);
    }

    [Fact]
    public void TextInput_HandleKey_TypesAndAdvancesCursor() {
        var     input       = new TextInput();
        string? changedText = null;
        input.OnTextChanged = text => changedText = text;

        input.Focus();
        Assert.True(input.IsFocused.AsT);

        var handledA = input.HandleKey(new KeyEventArgs(KeyCode.H, KeyModifiers.SHIFT, 'H'));
        var handledB = input.HandleKey(new KeyEventArgs(KeyCode.I, KeyModifiers.NONE,  'i'));

        Assert.True(handledA);
        Assert.True(handledB);
        Assert.Equal("Hi", input.Text.AsT);
        Assert.Equal(2,    input.CursorPosition.AsT);
        Assert.Equal("Hi", changedText);
    }

    [Fact]
    public void TextInput_HandleKey_BackspaceAndDelete() {
        var input = new TextInput("ABC");
        input.Focus();
        Assert.Equal(3, input.CursorPosition.AsT);

        // Backspace deletes 'C'
        var handledBs = input.HandleKey(new KeyEventArgs(KeyCode.BACKSPACE, KeyModifiers.NONE, '\b'));
        Assert.True(handledBs);
        Assert.Equal("AB", input.Text.AsT);
        Assert.Equal(2,    input.CursorPosition.AsT);

        // Move cursor left to position 1 (between 'A' and 'B')
        var handledLeft = input.HandleKey(new KeyEventArgs(KeyCode.ARROW_LEFT, KeyModifiers.NONE, '\0'));
        Assert.True(handledLeft);
        Assert.Equal(1, input.CursorPosition.AsT);

        // Delete deletes 'B'
        var handledDel = input.HandleKey(new KeyEventArgs(KeyCode.DELETE, KeyModifiers.NONE, '\0'));
        Assert.True(handledDel);
        Assert.Equal("A", input.Text.AsT);
        Assert.Equal(1,   input.CursorPosition.AsT);
    }

    [Fact]
    public void TextInput_HandleKey_ArrowNavigationAndWordHopping() {
        var input = new TextInput("One Two Three");
        input.Focus();
        Assert.Equal(13, input.CursorPosition.AsT);

        // Home key moves cursor to 0
        input.HandleKey(new KeyEventArgs(KeyCode.HOME, KeyModifiers.NONE, '\0'));
        Assert.Equal(0, input.CursorPosition.AsT);

        // End key moves cursor to 13
        input.HandleKey(new KeyEventArgs(KeyCode.END, KeyModifiers.NONE, '\0'));
        Assert.Equal(13, input.CursorPosition.AsT);

        // Ctrl + Left hops words backward
        input.HandleKey(new KeyEventArgs(KeyCode.ARROW_LEFT, KeyModifiers.LEFT_CTRL, '\0'));
        Assert.Equal(8, input.CursorPosition.AsT); // Start of "Three"

        input.HandleKey(new KeyEventArgs(KeyCode.ARROW_LEFT, KeyModifiers.LEFT_CTRL, '\0'));
        Assert.Equal(4, input.CursorPosition.AsT); // Start of "Two"

        input.HandleKey(new KeyEventArgs(KeyCode.ARROW_LEFT, KeyModifiers.LEFT_CTRL, '\0'));
        Assert.Equal(0, input.CursorPosition.AsT); // Start of "One"

        // Ctrl + Right hops words forward
        input.HandleKey(new KeyEventArgs(KeyCode.ARROW_RIGHT, KeyModifiers.LEFT_CTRL, '\0'));
        Assert.Equal(4, input.CursorPosition.AsT); // After "One "

        input.HandleKey(new KeyEventArgs(KeyCode.ARROW_RIGHT, KeyModifiers.LEFT_CTRL, '\0'));
        Assert.Equal(8, input.CursorPosition.AsT); // After "Two "

        input.HandleKey(new KeyEventArgs(KeyCode.ARROW_RIGHT, KeyModifiers.LEFT_CTRL, '\0'));
        Assert.Equal(13, input.CursorPosition.AsT); // End of "Three"
    }

    [Fact]
    public void TextInput_HorizontalScroll_KeepsCursorInViewport() {
        var input = new TextInput("0123456789ABCDEF") {
            BorderStyle = NKBorderStyle.GetBorderless(),
            Padding     = Spacing.Zero,
            Sizing      = new Sizing(Dimension.Chars(8), Dimension.Chars(1))
        };

        using var canvas        = new NKCharCanvas(8, 1);
        var       renderContext = new RenderContext(canvas);

        input.Focus();

        // Cursor at 16 (end)
        input.Render(renderContext, new Size2D(8, 1));

        // Viewport width is 8. Cursor is at 16.
        // ScrollOffset should have scrolled so cursor is in view (16 - 8 + 1 = 9).
        Assert.True(input.ScrollOffset > 0);
        Assert.Equal(9, input.ScrollOffset);
    }

    [Fact]
    public void TextInput_PasswordMasking_RendersMaskChar() {
        var input = new TextInput("Secret") {
            IsPassword  = true,
            MaskChar    = '*',
            BorderStyle = NKBorderStyle.GetBorderless(),
            Padding     = Spacing.Zero,
            Sizing      = new Sizing(Dimension.Chars(10), Dimension.Chars(1))
        };

        using var canvas        = new NKCharCanvas(10, 1);
        var       renderContext = new RenderContext(canvas);

        input.Render(renderContext, new Size2D(10, 1));

        for (var i = 0; i < 6; i++)
            Assert.Equal('*', canvas.Data[i, 0].Char);

        Assert.Equal("Secret", input.Text.AsT);
    }

    [Fact]
    public void TextInput_MaxLength_PreventsOverflow() {
        var input = new TextInput("1234") {
            MaxLength = 5
        };

        input.Focus();

        var handled5 = input.HandleKey(new KeyEventArgs(KeyCode.D5, KeyModifiers.NONE, '5'));
        var handled6 = input.HandleKey(new KeyEventArgs(KeyCode.D6, KeyModifiers.NONE, '6'));

        Assert.True(handled5);
        Assert.True(handled6);
        Assert.Equal("12345", input.Text.AsT);
        Assert.Equal(5,       input.CursorPosition.AsT);
    }

    [Fact]
    public void TextInput_ReadOnlyAndDisabled_RejectsInput() {
        var readOnlyInput = new TextInput("Fixed") {
            IsReadOnly = true
        };

        readOnlyInput.Focus();
        var typed = readOnlyInput.HandleKey(new KeyEventArgs(KeyCode.X,         KeyModifiers.NONE, 'X'));
        var bs    = readOnlyInput.HandleKey(new KeyEventArgs(KeyCode.BACKSPACE, KeyModifiers.NONE, '\b'));

        Assert.False(typed);
        Assert.True(bs); // Handled but rejected
        Assert.Equal("Fixed", readOnlyInput.Text.AsT);

        // Arrow navigation in read-only still works
        readOnlyInput.HandleKey(new KeyEventArgs(KeyCode.ARROW_LEFT, KeyModifiers.NONE, '\0'));
        Assert.Equal(4, readOnlyInput.CursorPosition.AsT);

        // Disabled element ignores focus and keys
        var disabledInput = new TextInput("Disabled") {
            IsEnabled = false
        };

        disabledInput.Focus();
        Assert.False(disabledInput.IsFocused.AsT);

        var handledDisabled = disabledInput.HandleKey(new KeyEventArgs(KeyCode.A, KeyModifiers.NONE, 'A'));
        Assert.False(handledDisabled);
    }

    [Fact]
    public void TextInput_MouseClick_FocusesAndSetsCursor() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var input = new TextInput("Hello World") {
            BorderStyle = NKBorderStyle.GetBorderless(),
            Padding     = Spacing.Zero,
            Sizing      = new Sizing(Dimension.Chars(20), Dimension.Chars(1))
        };

        using var canvas        = new NKCharCanvas(20, 1);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        input.Render(renderContext, new Size2D(20, 1));
        hitMap.Commit();

        Assert.False(input.IsFocused.AsT);

        // Click at character column 5 (space between Hello and World)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(5, 0), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(5, 0), true,  false));

        Assert.True(input.IsFocused.AsT);
        Assert.Equal(5, input.CursorPosition.AsT);
    }

    [Fact]
    public void TextInput_CursorBlink_TicksCorrectly() {
        var input = new TextInput("Test");
        input.Focus();

        // 300ms < 530ms
        input.Tick(TimeSpan.FromMilliseconds(300));

        // Another 300ms (total 600ms >= 530ms) -> toggles cursor invisible
        input.Tick(TimeSpan.FromMilliseconds(300));

        // Typing resets blink cycle
        input.HandleKey(new KeyEventArgs(KeyCode.S, KeyModifiers.NONE, 's'));
        Assert.Equal("Tests", input.Text.AsT);
    }

    [Fact]
    public void TextInput_CanvasBackground_InheritsParentColor() {
        var input = new TextInput("Test") {
            BorderStyle = NKBorderStyle.GetBorderless(),
            Padding     = Spacing.Zero,
            Sizing      = new Sizing(Dimension.Chars(10), Dimension.Chars(1))
        };

        using var canvas = new NKCharCanvas(10, 1);

        // Pre-fill canvas with custom background
        canvas.DrawRect(new AnsiChar(' ', new NKStyle(NKColor.White, NKColor.Blue)), 0, 0, 10, 1, 0);

        var renderContext = new RenderContext(canvas);
        input.Render(renderContext, new Size2D(10, 1));

        // Content cell should inherit parent Blue background
        Assert.Equal(NKColor.Blue, canvas.Data[0, 0].Style.BColor);
        Assert.Equal('T',          canvas.Data[0, 0].Char);
    }

    [Fact]
    public void TextInput_EnterKey_TriggersOnSubmit() {
        string? submittedText = null;

        var input = new TextInput("Command") {
            OnSubmit = text => submittedText = text
        };

        input.Focus();
        var handled = input.HandleKey(new KeyEventArgs(KeyCode.ENTER, KeyModifiers.NONE, '\r'));

        Assert.True(handled);
        Assert.Equal("Command", submittedText);
    }

    [Fact]
    public void TextInput_SetTextAndClear_WorkCorrectly() {
        var input = new TextInput("Initial");
        input.Focus();
        Assert.Equal(7, input.CursorPosition.AsT);

        input.SetText("New Text");
        Assert.Equal("New Text", input.Text.AsT);
        Assert.Equal(7,          input.CursorPosition.AsT);

        input.Clear();
        Assert.Equal(string.Empty, input.Text.AsT);
        Assert.Equal(0,            input.CursorPosition.AsT);
    }

    [Fact]
    public void TextInput_MouseDown_WhenNotActive_AutomaticallyFocuses() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var input = new TextInput("Inactive Input") {
            BorderStyle = NKBorderStyle.GetBorderless(),
            Padding     = Spacing.Zero,
            Sizing      = new Sizing(Dimension.Chars(20), Dimension.Chars(1))
        };

        using var canvas        = new NKCharCanvas(20, 1);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        input.Render(renderContext, new Size2D(20, 1));
        hitMap.Commit();

        Assert.False(input.IsFocused.AsT);
        Assert.False(input.IsActive.AsT);

        // Mouse Down at column 3 immediately activates/focuses the input
        var downEvent = new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(3, 0), false, false);
        dispatcher.Dispatch(hitMap, downEvent);

        Assert.True(input.IsFocused.AsT);
        Assert.True(input.IsActive.AsT);
        Assert.Equal(3, input.CursorPosition.AsT);
    }

    [Fact]
    public void TextInput_AutoFocusOnClick_Disabled_DoesNotFocus() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var input = new TextInput("Test") {
            AutoFocusOnClick = false,
            BorderStyle      = NKBorderStyle.GetBorderless(),
            Padding          = Spacing.Zero,
            Sizing           = new Sizing(Dimension.Chars(10), Dimension.Chars(1))
        };

        using var canvas        = new NKCharCanvas(10, 1);
        var       renderContext = new RenderContext(canvas, hitMap);

        hitMap.Clear();
        input.Render(renderContext, new Size2D(10, 1));
        hitMap.Commit();

        Assert.False(input.IsFocused.AsT);

        // Click at column 2
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(2, 0), false, false));
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(2, 0), true,  false));

        Assert.False(input.IsFocused.AsT);
        Assert.False(input.IsActive.AsT);
    }

    [Fact]
    public void TextInput_IsActive_AliasesIsFocused_Correctly() {
        var input = new TextInput("Test");

        Assert.False(input.IsActive.AsT);
        Assert.False(input.IsFocused.AsT);

        input.Activate();
        Assert.True(input.IsActive.AsT);
        Assert.True(input.IsFocused.AsT);

        input.Deactivate();
        Assert.False(input.IsActive.AsT);
        Assert.False(input.IsFocused.AsT);
    }

    [Fact]
    public void TextInput_BlurOnClickOutside_BlursActiveInput() {
        var hitMap     = new HitMap();
        var dispatcher = new ElementsMouseDispatcher();

        var input = new TextInput("Focus Me") {
            BlurOnClickOutside = true,
            BorderStyle        = NKBorderStyle.GetBorderless(),
            Padding            = Spacing.Zero,
            Sizing             = new Sizing(Dimension.Chars(10), Dimension.Chars(1))
        };

        using var canvas        = new NKCharCanvas(30, 10);
        var       renderContext = new RenderContext(canvas, hitMap);

        input.Focus();
        Assert.True(input.IsFocused.AsT);

        hitMap.Clear();
        input.Render(renderContext, new Size2D(10, 1));
        hitMap.Commit();

        // Click at (20, 5) which is outside the input box (0..10, 0..1)
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(20, 5), false, false));

        Assert.False(input.IsFocused.AsT);
        Assert.False(input.IsActive.AsT);
    }
}