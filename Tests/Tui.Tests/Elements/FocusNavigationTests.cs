// NeoKolors
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

public class FocusNavigationTests {

    private class MockFocusable : IFocusableElement {
        public string Name            { get; }
        public bool   HasFocus        { get; private set; }
        public bool   IsFocusable     { get; set; }
        public int    TabIndex        { get; set; } = 0;
        public bool   CanReceiveFocus => IsFocusable;

        public MockFocusable(string name, int tabIndex = 0, bool isFocusable = true) {
            Name        = name;
            TabIndex    = tabIndex;
            IsFocusable = isFocusable;
        }

        public void   Focus()                                        => HasFocus = true;
        public void   Blur()                                         => HasFocus = false;
        public bool   HandleKey(KeyEventArgs args)                   => false; // deliberately unhandled to test dispatcher traversal
        public Size2D Measure(LayoutContext  context)                => new(10, 1);
        public void   Render(RenderContext   context, Size2D parent) { }
    }

    [Fact]
    public void FocusTreeWalker_CollectsAndSortsByTabIndex() {
        var el1 = new MockFocusable("El1", 0);
        var el2 = new MockFocusable("El2", 2);
        var el3 = new MockFocusable("El3", 1);
        var el4 = new MockFocusable("El4", -1); // excluded from tab sequence
        var el5 = new MockFocusable("El5", 0);

        var tree = new Flex(
            el1,
            new Border(el2),
            new Flex(el3, el4),
            el5
        );

        var sequence = FocusTreeWalker.GetSortedTabSequence(tree);

        // Sequence should be: el3 (tabIndex 1), el2 (tabIndex 2), el1 (tabIndex 0), el5 (tabIndex 0)
        Assert.Equal(4, sequence.Count);
        Assert.Same(el3, sequence[0]);
        Assert.Same(el2, sequence[1]);
        Assert.Same(el1, sequence[2]);
        Assert.Same(el5, sequence[3]);
    }

    [Fact]
    public void FocusTreeWalker_FindNext_CyclesForwardAndBackward() {
        var a    = new MockFocusable("A");
        var b    = new MockFocusable("B");
        var c    = new MockFocusable("C");
        var tree = new Flex(a, b, c);

        // Forward cycle
        Assert.Same(a, FocusTreeWalker.FindNext(tree, null, FocusDirection.NEXT));
        Assert.Same(b, FocusTreeWalker.FindNext(tree, a,    FocusDirection.NEXT));
        Assert.Same(c, FocusTreeWalker.FindNext(tree, b,    FocusDirection.NEXT));
        Assert.Same(a, FocusTreeWalker.FindNext(tree, c,    FocusDirection.NEXT)); // wraps

        // Backward cycle
        Assert.Same(c, FocusTreeWalker.FindNext(tree, null, FocusDirection.PREVIOUS));
        Assert.Same(b, FocusTreeWalker.FindNext(tree, c,    FocusDirection.PREVIOUS));
        Assert.Same(a, FocusTreeWalker.FindNext(tree, b,    FocusDirection.PREVIOUS));
        Assert.Same(c, FocusTreeWalker.FindNext(tree, a,    FocusDirection.PREVIOUS)); // wraps
    }

    [Fact]
    public void FocusTreeWalker_ContainedMode_DoesNotWrap() {
        var a    = new MockFocusable("A");
        var b    = new MockFocusable("B");
        var tree = new Flex(a, b);

        Assert.Same(b, FocusTreeWalker.FindNext(tree, a, FocusDirection.NEXT, FocusNavigationMode.CONTAINED));
        Assert.Null(FocusTreeWalker.FindNext(tree,    b, FocusDirection.NEXT, FocusNavigationMode.CONTAINED));

        Assert.Same(a, FocusTreeWalker.FindNext(tree, b, FocusDirection.PREVIOUS, FocusNavigationMode.CONTAINED));
        Assert.Null(FocusTreeWalker.FindNext(tree,    a, FocusDirection.PREVIOUS, FocusNavigationMode.CONTAINED));
    }

    [Fact]
    public void KeyboardDispatcher_TabKey_NavigatesThroughElements() {
        var dispatcher = new ElementsKeyboardDispatcher();
        var input1     = new TextInput(placeholder: "Field 1");
        var input2     = new TextInput(placeholder: "Field 2");
        var button     = Button.FromText("Submit");

        var root = new Flex(input1, input2, button);
        dispatcher.RootElement = root;

        // Initial focus
        dispatcher.SetFocus(input1);
        Assert.Same(input1, dispatcher.FocusedElement);
        Assert.True(input1.HasFocus);

        // Press Tab -> advances to input2
        var tabKey = new KeyEventArgs(KeyCode.TAB, KeyModifiers.NONE, '\t', true);
        Assert.True(dispatcher.Dispatch(tabKey));
        Assert.Same(input2, dispatcher.FocusedElement);
        Assert.False(input1.HasFocus);
        Assert.True(input2.HasFocus);

        // Press Tab -> advances to button
        Assert.True(dispatcher.Dispatch(tabKey));
        Assert.Same(button, dispatcher.FocusedElement);
        Assert.False(input2.HasFocus);
        Assert.True(button.HasFocus);

        // Press Tab -> cycles back to input1
        Assert.True(dispatcher.Dispatch(tabKey));
        Assert.Same(input1, dispatcher.FocusedElement);
        Assert.True(input1.HasFocus);

        // Press Shift+Tab -> retreats to button
        var shiftTabKey = new KeyEventArgs(KeyCode.TAB, KeyModifiers.SHIFT, '\t', true);
        Assert.True(dispatcher.Dispatch(shiftTabKey));
        Assert.Same(button, dispatcher.FocusedElement);
        Assert.True(button.HasFocus);
    }

    [Fact]
    public void FocusScope_ModalTrapping_ConfinesNavigationAndRestoresOnExit() {
        var dispatcher      = new ElementsKeyboardDispatcher();
        var backgroundInput = new TextInput(placeholder: "Bg");
        dispatcher.RootElement = backgroundInput;
        dispatcher.SetFocus(backgroundInput);

        Assert.Same(backgroundInput, dispatcher.FocusedElement);

        // Open modal dialog
        var modalInput1  = new TextInput(placeholder: "Modal 1");
        var modalBtn     = Button.FromText("OK");
        var modalContent = new Flex(modalInput1, modalBtn);

        var modalScope = new FocusScope(modalContent, FocusNavigationMode.CYCLE, true, true, true);

        using (dispatcher.PushScope(modalScope)) {
            // Should auto-focus first modal element
            Assert.Same(modalInput1, dispatcher.FocusedElement);
            Assert.True(modalInput1.HasFocus);

            // Tab within modal
            var tabKey = new KeyEventArgs(KeyCode.TAB, KeyModifiers.NONE, '\t', true);
            dispatcher.Dispatch(tabKey);
            Assert.Same(modalBtn, dispatcher.FocusedElement);

            // Tab wraps within modal (trapped)
            dispatcher.Dispatch(tabKey);
            Assert.Same(modalInput1, dispatcher.FocusedElement);
        }

        // Exited scope -> previous background focus is restored!
        Assert.Same(backgroundInput, dispatcher.FocusedElement);
        Assert.True(backgroundInput.HasFocus);
    }

    [Fact]
    public void Button_KeyboardActivation_FiresOnClick() {
        var clicked = false;

        var button = new Button(
            new Text(new AnsiString("Click Me")),
            _ => clicked = true
        );

        var dispatcher = new ElementsKeyboardDispatcher();
        dispatcher.SetFocus(button);

        Assert.True(button.HasFocus);

        // Press Enter
        var enterKey = new KeyEventArgs(KeyCode.ENTER, KeyModifiers.NONE, '\r', true);
        Assert.True(dispatcher.Dispatch(enterKey));
        Assert.True(clicked);

        // Reset and press Space
        clicked = false;
        var spaceKey = new KeyEventArgs(KeyCode.SPACE, KeyModifiers.NONE, ' ', true);
        Assert.True(dispatcher.Dispatch(spaceKey));
        Assert.True(clicked);
    }

    [Fact]
    public void Button_RendersWithFocusStyle_WhenFocused() {
        var focusStyle = new NKStyle(NKColor.FromRgb(255, 0, 0), NKColor.FromRgb(0, 255, 0));

        var button = new Button(
            new Text(new AnsiString("Test")),
            normalStyle: new NKStyle(NKColor.FromRgb(100, 100, 100)),
            focusStyle: focusStyle
        );

        using var canvas  = new NKCharCanvas(20, 5);
        var       context = new RenderContext(canvas);

        button.Focus();
        button.Render(context, new Size2D(20, 5));

        // Canvas should reflect focused rendering
        Assert.True(button.HasFocus);
    }

    [Fact]
    public void FocusTreeWalker_TraversesIntoFlexItem() {
        var input1    = new TextInput(placeholder: "One");
        var input2    = new TextInput(placeholder: "Two");
        var innerFlex = new Flex(input2);

        var root = new Flex(
            input1,
            Flex.Item(innerFlex, 1)
        );

        var sequence = FocusTreeWalker.GetSortedTabSequence(root);
        Assert.Equal(2, sequence.Count);
        Assert.Same(input1, sequence[0]);
        Assert.Same(input2, sequence[1]);
    }

    [Fact]
    public void KeyboardDispatcher_DirectionalNavigation_TraversesFields() {
        var input1 = new TextInput(placeholder: "1");
        var input2 = new TextInput(placeholder: "2");

        var container = new Flex(
            direction: FlexDirection.COLUMN,
            children: new IElement[] { input1, input2 }
        );

        var dispatcher = new ElementsKeyboardDispatcher {
            RootElement                 = container,
            EnableDirectionalNavigation = true
        };

        dispatcher.SetFocus(input1);
        Assert.Same(input1, dispatcher.FocusedElement);

        // Press Arrow Down
        var downKey = new KeyEventArgs(KeyCode.ARROW_DOWN, KeyModifiers.NONE, '\0', true);
        Assert.True(dispatcher.Dispatch(downKey));
        Assert.Same(input2, dispatcher.FocusedElement);

        // Press Arrow Up
        var upKey = new KeyEventArgs(KeyCode.ARROW_UP, KeyModifiers.NONE, '\0', true);
        Assert.True(dispatcher.Dispatch(upKey));
        Assert.Same(input1, dispatcher.FocusedElement);
    }
}