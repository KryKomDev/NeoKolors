// NeoKolors
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

public class ConfigMenuTests {
    private static IElement BuildLabel(string text, IFocusableElement field, Action<IFocusableElement> setFocus) {
        var isFocused = field.HasFocus;

        var style = isFocused
            ? new NKStyle(NKColor.Black, NKColor.Cyan, NKTextStyles.BOLD)
            : new NKStyle(NKColor.White);

        var labelText = new Text(new AnsiString($" {text} ", style));

        return new MouseRegion(
            labelText,
            _ => setFocus(field)
        );
    }

    [Fact]
    public void ConfigLabel_HighlightsWhenAssociatedFieldHasFocus() {
        var input1 = new TextInput("Value1") { BorderStyle = NKBorderStyle.Borderless };
        var input2 = new TextInput("Value2") { BorderStyle = NKBorderStyle.Borderless };

        var dispatcher = new ElementsKeyboardDispatcher();

        var label1 = (MouseRegion)BuildLabel("Name:",   input1, dispatcher.SetFocus);
        var label2 = (MouseRegion)BuildLabel("Author:", input2, dispatcher.SetFocus);

        var root = new Flex(
            direction: FlexDirection.COLUMN,
            children: new IElement[] {
                new Flex(label1, input1),
                new Flex(label2, input2)
            }
        );

        dispatcher.RootElement = root;

        // Initially no focus
        Assert.False(input1.HasFocus);
        Assert.False(input2.HasFocus);

        // Focus input1
        dispatcher.SetFocus(input1);
        Assert.True(input1.HasFocus);
        Assert.False(input2.HasFocus);

        // Rebuild labels (declarative UI re-render)
        var renderedLabel1 = (MouseRegion)BuildLabel("Name:",   input1, dispatcher.SetFocus);
        var renderedLabel2 = (MouseRegion)BuildLabel("Author:", input2, dispatcher.SetFocus);

        var text1 = Assert.IsType<Text>(renderedLabel1.Child);
        var text2 = Assert.IsType<Text>(renderedLabel2.Child);

        // Label 1 should have Cyan background and Black text (bold)
        Assert.Equal(NKColor.Cyan,  text1.Content.AsT.Styles[0].Style.BColor);
        Assert.Equal(NKColor.Black, text1.Content.AsT.Styles[0].Style.FColor);
        Assert.True(text1.Content.AsT.Styles[0].Style.Styles.HasFlag(NKTextStyles.BOLD));

        // Label 2 should have normal White text
        Assert.Equal(NKColor.White, text2.Content.AsT.Styles[0].Style.FColor);
        Assert.True(text2.Content.AsT.Styles[0].Style.BColor.IsDefault || text2.Content.AsT.Styles[0].Style.BColor.IsInherit);

        // Move focus to input2
        dispatcher.SetFocus(input2);
        Assert.False(input1.HasFocus);
        Assert.True(input2.HasFocus);

        var updatedLabel1 = (MouseRegion)BuildLabel("Name:",   input1, dispatcher.SetFocus);
        var updatedLabel2 = (MouseRegion)BuildLabel("Author:", input2, dispatcher.SetFocus);

        var updatedText1 = Assert.IsType<Text>(updatedLabel1.Child);
        var updatedText2 = Assert.IsType<Text>(updatedLabel2.Child);

        // Label 1 reverted to normal
        Assert.Equal(NKColor.White, updatedText1.Content.AsT.Styles[0].Style.FColor);

        // Label 2 is now highlighted
        Assert.Equal(NKColor.Cyan,  updatedText2.Content.AsT.Styles[0].Style.BColor);
        Assert.Equal(NKColor.Black, updatedText2.Content.AsT.Styles[0].Style.FColor);
    }

    [Fact]
    public void ConfigLabel_ClickingLabelSetsFocusToAssociatedField() {
        var input      = new TextInput("TestValue");
        var dispatcher = new ElementsKeyboardDispatcher();

        var label = (MouseRegion)BuildLabel("Name:", input, dispatcher.SetFocus);
        var root  = new Flex(label, input);
        dispatcher.RootElement = root;

        Assert.False(input.HasFocus);

        // Simulate click on label MouseRegion
        var mouseArgs = new ElementMouseEventArgs(
            MouseButton.LEFT,
            Point2D.Zero,
            Point2D.Zero,
            KeyModifiers.NONE,
            false,
            true,
            true,
            false,
            false,
            label
        );

        label.OnClick.AsT?.Invoke(mouseArgs);

        Assert.True(input.HasFocus);
        Assert.Same(input, dispatcher.FocusedElement);
    }

    [Fact]
    public void ProportionModeButton_EnterKeyTogglesMode() {
        var isMonospace = true;

        var button = Button.FromText(
            isMonospace ? "Monospaced" : "Variable",
            _ => {
                isMonospace = !isMonospace;
            },
            borderStyle: NKBorderStyle.Borderless,
            focusStyle: NKStyle.Inherit
        );

        var dispatcher = new ElementsKeyboardDispatcher {
            RootElement = button
        };

        dispatcher.SetFocus(button);

        Assert.True(isMonospace);

        // Press Enter key
        var enterEvent = new KeyEventArgs(KeyCode.ENTER, KeyModifiers.NONE, '\r', true);
        var handled    = dispatcher.Dispatch(enterEvent);

        Assert.True(handled);
        Assert.False(isMonospace);

        // Press Space key to toggle back
        var spaceEvent = new KeyEventArgs(KeyCode.SPACE, KeyModifiers.NONE, ' ', true);
        handled = dispatcher.Dispatch(spaceEvent);

        Assert.True(handled);
        Assert.True(isMonospace);
    }

    [Fact]
    public void ConfigNavigation_WithNonFocusableHeaderDropdowns_WrapsCleanlyAcrossStartAndEnd() {
        var firstField = new TextInput("First") { BorderStyle = NKBorderStyle.Borderless };
        var lastField  = new TextInput("Last") { BorderStyle  = NKBorderStyle.Borderless };

        IElement BuildTree() {
            var fileBtn = new DropdownButton(new Text(new AnsiString("File"))) { IsFocusable = false, TabIndex = -1 };
            var helpBtn = new DropdownButton(new Text(new AnsiString("Help"))) { IsFocusable = false, TabIndex = -1 };
            var header  = new Flex(fileBtn, helpBtn);
            var body    = new ScrollViewer(new Flex(firstField, lastField));

            return new Flex(direction: FlexDirection.COLUMN, children: new IElement[] { header, body });
        }

        var dispatcher = new ElementsKeyboardDispatcher {
            RootElement = BuildTree()
        };

        dispatcher.SetFocus(firstField);

        // Going backwards past start wraps directly to lastField
        var tabBack = new KeyEventArgs(KeyCode.TAB, KeyModifiers.SHIFT, '\t', true);
        Assert.True(dispatcher.Dispatch(tabBack));
        Assert.Same(lastField, dispatcher.FocusedElement);
        Assert.True(lastField.HasFocus);

        // Rebuild UI tree (like EditorApp does on every keypress)
        dispatcher.RootElement = BuildTree();

        // Going forwards past end wraps directly back to firstField
        var tabForward = new KeyEventArgs(KeyCode.TAB, KeyModifiers.NONE, '\t', true);
        Assert.True(dispatcher.Dispatch(tabForward));
        Assert.Same(firstField, dispatcher.FocusedElement);
        Assert.True(firstField.HasFocus);
    }
}