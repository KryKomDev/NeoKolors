// NeoKolors
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

public class ElementsKeyboardDispatcherTests {

    private class MockFocusableElement : IFocusableElement {
        public bool               HasFocus     { get; private set; }
        public List<KeyEventArgs> ReceivedKeys { get; } = [];

        public void Focus() => HasFocus = true;
        public void Blur()  => HasFocus = false;

        public bool HandleKey(KeyEventArgs args) {
            ReceivedKeys.Add(args);

            return true;
        }

        public Size2D Measure(LayoutContext context) => new(10, 1);

        public void Render(RenderContext context, Size2D parent) {
            context.RegisterHitTarget(this, new Rect2D(0, 0, parent.X, parent.Y), HitTestBehavior.OPAQUE);
        }
    }

    [Fact]
    public void SetFocus_SwitchesFocusBetweenElements() {
        var dispatcher = new ElementsKeyboardDispatcher();
        var elem1      = new MockFocusableElement();
        var elem2      = new MockFocusableElement();

        dispatcher.SetFocus(elem1);
        Assert.Same(elem1, dispatcher.FocusedElement);
        Assert.True(elem1.HasFocus);
        Assert.False(elem2.HasFocus);

        dispatcher.SetFocus(elem2);
        Assert.Same(elem2, dispatcher.FocusedElement);
        Assert.False(elem1.HasFocus);
        Assert.True(elem2.HasFocus);

        dispatcher.ClearFocus();
        Assert.Null(dispatcher.FocusedElement);
        Assert.False(elem2.HasFocus);
    }

    [Fact]
    public void Dispatch_RoutesKeyToFocusedElementOnly() {
        var dispatcher = new ElementsKeyboardDispatcher();
        var elem1      = new MockFocusableElement();
        var key        = new KeyEventArgs(KeyCode.A, KeyModifiers.NONE, 'a', true);

        // Not focused -> Dispatch returns false
        Assert.False(dispatcher.Dispatch(key));
        Assert.Empty(elem1.ReceivedKeys);

        // Focus elem1 -> Dispatch consumes key
        dispatcher.SetFocus(elem1);
        Assert.True(dispatcher.Dispatch(key));
        Assert.Single(elem1.ReceivedKeys);
        Assert.Equal('a', elem1.ReceivedKeys[0].Char);
    }

    [Fact]
    public void MouseDispatcher_AutomaticallyFocusesHitFocusableElement() {
        var mouseDispatcher    = new ElementsMouseDispatcher();
        var keyboardDispatcher = new ElementsKeyboardDispatcher();
        mouseDispatcher.KeyboardDispatcher = keyboardDispatcher;

        var screen        = new NKCharScreen(new Size2D(30, 10));
        var hitMap        = new HitMap();
        var renderContext = new RenderContext(screen, hitMap);

        var focusable = new MockFocusableElement();
        hitMap.Clear();
        focusable.Render(renderContext, new Size2D(10, 2));
        hitMap.Commit();

        // Mouse click on the focusable element at (3, 1)
        var mouseDown = new MouseEventArgs(MouseButton.LEFT, KeyModifiers.NONE, new Point2D(3, 1), false, false);
        mouseDispatcher.Dispatch(hitMap, mouseDown);

        Assert.Same(focusable, keyboardDispatcher.FocusedElement);
        Assert.True(focusable.HasFocus);
    }

    [Fact]
    public void TextInput_AsFocusableElement_TypesViaKeyboardDispatcher() {
        var keyboardDispatcher = new ElementsKeyboardDispatcher();
        var input              = new TextInput(placeholder: "Name...");

        keyboardDispatcher.SetFocus(input);
        Assert.Same(input, keyboardDispatcher.FocusedElement);
        Assert.True(input.HasFocus);

        var keyA = new KeyEventArgs(KeyCode.A, KeyModifiers.NONE, 'A', true);
        var keyB = new KeyEventArgs(KeyCode.B, KeyModifiers.NONE, 'b', true);

        Assert.True(keyboardDispatcher.Dispatch(keyA));
        Assert.True(keyboardDispatcher.Dispatch(keyB));

        Assert.Equal("Ab", input.Text.AsT);
    }
}