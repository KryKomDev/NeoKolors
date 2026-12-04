// NeoKolors
// Copyright (c) 2026 KryKom

using NeoKolors.Console;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Coordinates focus and dispatches console keyboard events to the currently focused
///     <see cref="IFocusableElement" />.
///     Supports hierarchical focus scopes, tab sequence traversal, and directional navigation.
/// </summary>
public class ElementsKeyboardDispatcher {
    private          IFocusableElement? _focusedElement;
    private readonly Stack<FocusScope>  _scopeStack = new();

    /// <summary>
    ///     Occurs when the focused element changes.
    /// </summary>
    public event Action<IFocusableElement?>? FocusChanged;

    /// <summary>
    ///     Gets or sets the root visual element of the application for focus tree traversal.
    /// </summary>
    public IElement? RootElement { get; set; }

    /// <summary>
    ///     Gets the currently active focus scope, if any.
    /// </summary>
    public FocusScope? ActiveScope => _scopeStack.Count > 0 ? _scopeStack.Peek() : null;

    /// <summary>
    ///     Gets or sets whether Tab / Shift+Tab navigation is automatically handled when
    ///     unconsumed. Default is true.
    /// </summary>
    public bool EnableTabNavigation { get; set; } = true;

    /// <summary>
    ///     Gets or sets whether directional arrow key navigation (Up/Down/Left/Right) is handled
    ///     when unconsumed. Default is false.
    /// </summary>
    public bool EnableDirectionalNavigation { get; set; } = false;

    /// <summary>
    ///     Gets the element currently holding keyboard focus, if any.
    /// </summary>
    public IFocusableElement? FocusedElement {
        get {
            if (_focusedElement is { HasFocus: false })
                _focusedElement = null;

            return _focusedElement;
        }
    }

    /// <summary>
    ///     Sets the focused element, blurring the previously focused element if different.
    /// </summary>
    /// <param name="element">The new element to focus, or <c>null</c> to clear focus.</param>
    public void SetFocus(IFocusableElement? element) {
        if (ReferenceEquals(_focusedElement, element))
            return;

        var prev = _focusedElement;
        _focusedElement = element;

        if (prev is { HasFocus: true })
            prev.Blur();

        if (element is { HasFocus: false })
            element.Focus();

        FocusChanged?.Invoke(element);
    }

    /// <summary>
    ///     Clears the current keyboard focus.
    /// </summary>
    public void ClearFocus() => SetFocus(null);

    /// <summary>
    ///     Pushes a new focus scope onto the scope stack (e.g. for modal dialogs, forms, or
    ///     menus).
    /// </summary>
    /// <param name="scope">The focus scope to activate.</param>
    /// <returns>An <see cref="IDisposable" /> that automatically pops the scope when disposed.</returns>
    public IDisposable PushScope(FocusScope scope) {
        scope.PreviousFocusedElement = FocusedElement;
        _scopeStack.Push(scope);

        if (scope.AutoFocusFirst)
            FocusFirst(scope.Root ?? RootElement);

        return new ScopeDisposable(this, scope);
    }

    /// <summary>
    ///     Pops the top focus scope and restores the previous focus if configured.
    /// </summary>
    public void PopScope() {
        if (_scopeStack.Count == 0)
            return;

        var popped = _scopeStack.Pop();

        if (popped.RestoreFocusOnExit && popped.PreviousFocusedElement != null)
            SetFocus(popped.PreviousFocusedElement);
    }

    /// <summary>
    ///     Moves focus in the specified direction within the current active scope or root element.
    /// </summary>
    public bool MoveFocus(FocusDirection direction) {
        var root = ActiveScope?.Root ?? RootElement;

        if (root == null)
            return false;

        var mode = ActiveScope?.NavigationMode ?? FocusNavigationMode.CYCLE;
        var next = FocusTreeWalker.FindNext(root, FocusedElement, direction, mode);

        if (next != null) {
            SetFocus(next);

            return true;
        }

        return false;
    }

    /// <summary>
    ///     Focuses the first eligible focusable element within the specified container or root.
    /// </summary>
    public bool FocusFirst(IElement? container = null) {
        var root = container ?? ActiveScope?.Root ?? RootElement;

        if (root == null)
            return false;

        var first = FocusTreeWalker.FindFirst(root);

        if (first != null) {
            SetFocus(first);

            return true;
        }

        return false;
    }

    /// <summary>
    ///     Focuses the last eligible focusable element within the specified container or root.
    /// </summary>
    public bool FocusLast(IElement? container = null) {
        var root = container ?? ActiveScope?.Root ?? RootElement;

        if (root == null)
            return false;

        var last = FocusTreeWalker.FindLast(root);

        if (last != null) {
            SetFocus(last);

            return true;
        }

        return false;
    }

    /// <summary>
    ///     Dispatches an incoming console key event.
    ///     Delivers to the focused element first; if unconsumed, handles Tab navigation,
    ///     directional navigation, and modal scope exit.
    /// </summary>
    /// <param name="args">The key event arguments.</param>
    /// <returns><c>true</c> if the event was consumed; otherwise, <c>false</c>.</returns>
    public bool Dispatch(KeyEventArgs args) {
        if (!args.Down)
            return false;

        // 1. Give the currently focused element first opportunity to consume the key
        var focused = FocusedElement;

        if (focused != null && focused.HandleKey(args))
            return true;

        // 2. Tab Navigation
        if (EnableTabNavigation && args.Key == KeyCode.TAB) {
            var isShift = (args.Modifiers & KeyModifiers.SHIFT) != 0;

            return MoveFocus(isShift ? FocusDirection.PREVIOUS : FocusDirection.NEXT);
        }

        // 4. Directional Navigation (when enabled)
        if (EnableDirectionalNavigation) {
            var dir = args.Key switch {
                KeyCode.ARROW_UP    => FocusDirection.UP,
                KeyCode.ARROW_DOWN  => FocusDirection.DOWN,
                KeyCode.ARROW_LEFT  => FocusDirection.LEFT,
                KeyCode.ARROW_RIGHT => FocusDirection.RIGHT,
                _                   => (FocusDirection?)null
            };

            if (dir.HasValue && MoveFocus(dir.Value))
                return true;
        }

        // 5. Escape handling for active scope
        if (args.Key == KeyCode.ESCAPE && _scopeStack.Count > 0) {
            PopScope();

            return true;
        }

        return false;
    }

    private sealed class ScopeDisposable : IDisposable {
        private readonly ElementsKeyboardDispatcher _dispatcher;
        private readonly FocusScope                 _scope;
        private          bool                       _disposed;

        public ScopeDisposable(ElementsKeyboardDispatcher dispatcher, FocusScope scope) {
            _dispatcher = dispatcher;
            _scope      = scope;
        }

        public void Dispose() {
            if (_disposed)
                return;

            _disposed = true;

            if (_dispatcher.ActiveScope == _scope)
                _dispatcher.PopScope();
        }
    }
}