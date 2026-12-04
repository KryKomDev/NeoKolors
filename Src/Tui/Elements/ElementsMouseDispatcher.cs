// NeoKolors
// Copyright (c) krystof 2026

using Metriks;
using NeoKolors.Console;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Dispatches incoming console mouse events to the registered hit targets from a render
///     pass.
///     Coordinates hover transitions, button presses, click detection, and event bubbling.
/// </summary>
public class ElementsMouseDispatcher {

    private readonly List<HitTarget> _lastHoveredTargets = [];
    private          HitTarget?      _pressedTarget;
    private          Rect2D?         _pressedBounds;
    private          object?         _pressedElement;
    private          MouseButton     _pressedButton = MouseButton.RELEASE;

    /// <summary>
    ///     Gets the target currently pressed down, if any.
    /// </summary>
    public HitTarget? PressedTarget => _pressedTarget;

    /// <summary>
    ///     Gets the targets hovered during the most recent mouse event.
    /// </summary>
    public IReadOnlyList<HitTarget> HoveredTargets => _lastHoveredTargets;

    /// <summary>
    ///     Gets or sets the associated keyboard dispatcher used to track focused elements on mouse
    ///     interactions.
    /// </summary>
    public ElementsKeyboardDispatcher? KeyboardDispatcher { get; set; }

    /// <summary>
    ///     Raised when hover, press, or interactive visual state transitions occur during dispatch
    ///     or hover refresh.
    /// </summary>
    public event Action? VisualStateChanged;

    /// <summary>
    ///     Dispatches an incoming console <see cref="MouseEventArgs" /> to the active targets in
    ///     the specified <see cref="HitMap" />.
    /// </summary>
    /// <param name="hitMap">The hit map containing targets registered during the last render pass.</param>
    /// <param name="m">The raw console mouse event arguments.</param>
    public void Dispatch(HitMap hitMap, MouseEventArgs m) {
        if (hitMap == null)
            return;

        var currentHits   = hitMap.HitTest(m.Position);
        var visualChanged = false;

        // 1. Process Hover Transitions (MouseEnter / MouseLeave)
        for (var i = _lastHoveredTargets.Count - 1; i >= 0; i--) {
            var prev = _lastHoveredTargets[i];

            var stillHovered = currentHits.Any(
                curr =>
                    ReferenceEquals(curr, prev)                                                                   ||
                    (curr.Element != null && prev.Element != null && ReferenceEquals(curr.Element, prev.Element)) ||
                    curr.GlobalBounds.Equals(prev.GlobalBounds)
            );

            if (!stillHovered) {
                var wasFlag = prev.IsHovered?.Get() ?? false;
                prev.IsHovered?.Set(false);

                if (wasFlag || prev.OnMouseLeave != null)
                    visualChanged = true;

                var localPos = m.Position - prev.LocalOrigin;

                var leaveArgs = new ElementMouseEventArgs(
                    m.Button,
                    m.Position,
                    localPos,
                    m.Modifiers,
                    false,
                    false,
                    false,
                    false,
                    false,
                    prev.Element
                );

                prev.OnMouseLeave?.Invoke(leaveArgs);
            }
        }

        for (var i = 0; i < currentHits.Count; i++) {
            var curr = currentHits[i];

            var wasHovered = _lastHoveredTargets.Any(
                prev =>
                    ReferenceEquals(curr, prev)                                                                   ||
                    (curr.Element != null && prev.Element != null && ReferenceEquals(curr.Element, prev.Element)) ||
                    curr.GlobalBounds.Equals(prev.GlobalBounds)
            );

            var hadFlag = curr.IsHovered?.Get() ?? false;
            curr.IsHovered?.Set(true);

            if (!hadFlag || !wasHovered)
                visualChanged = true;

            if (!wasHovered) {
                var localPos = m.Position - curr.LocalOrigin;

                var enterArgs = new ElementMouseEventArgs(
                    m.Button,
                    m.Position,
                    localPos,
                    m.Modifiers,
                    false,
                    false,
                    false,
                    false,
                    true,
                    curr.Element
                );

                curr.OnMouseEnter?.Invoke(enterArgs);
            }
        }

        _lastHoveredTargets.Clear();
        _lastHoveredTargets.AddRange(currentHits);

        // 2. Process Cursor Movement (MouseMove)
        if (m.Moved)
            foreach (var target in currentHits) {
                var localPos = m.Position - target.LocalOrigin;

                var moveArgs = new ElementMouseEventArgs(
                    m.Button,
                    m.Position,
                    localPos,
                    m.Modifiers,
                    false,
                    false,
                    false,
                    true,
                    true,
                    target.Element
                );

                target.OnMouseMove?.Invoke(moveArgs);

                if (moveArgs.Handled)
                    break;
            }

        // 3. Process Mouse Down (Press)
        if (m.IsPress) {
            if (currentHits.Count > 0) {
                visualChanged   = true;
                _pressedTarget  = currentHits[0];
                _pressedBounds  = _pressedTarget.GlobalBounds;
                _pressedElement = _pressedTarget.Element;
                _pressedButton  = m.Button;

                for (var i = 0; i < currentHits.Count; i++)
                    if (currentHits[i].Element is IFocusableElement { CanReceiveFocus: true, IsFocusable: true } focusable) {
                        KeyboardDispatcher?.SetFocus(focusable);

                        break;
                    }
            }

            foreach (var target in currentHits) {
                target.IsPressed?.Set(true);

                var localPos = m.Position - target.LocalOrigin;

                var pressArgs = new ElementMouseEventArgs(
                    m.Button,
                    m.Position,
                    localPos,
                    m.Modifiers,
                    true,
                    false,
                    false,
                    false,
                    true,
                    target.Element
                );

                target.OnMouseDown?.Invoke(pressArgs);

                if (pressArgs.Handled)
                    break;
            }
        }

        // 4. Process Mouse Up (Release) & Completed Click
        if (m.IsRelease) {
            _pressedTarget?.IsPressed?.Set(false);

            foreach (var target in currentHits) {
                target.IsPressed?.Set(false);

                var localPos = m.Position - target.LocalOrigin;

                var releaseArgs = new ElementMouseEventArgs(
                    m.Button,
                    m.Position,
                    localPos,
                    m.Modifiers,
                    false,
                    true,
                    false,
                    false,
                    true,
                    target.Element
                );

                target.OnMouseUp?.Invoke(releaseArgs);

                if (releaseArgs.Handled)
                    break;
            }

            // Click detection: A full click occurred if the release occurs on the target that was pressed
            var isClickOnPressed = false;

            if (_pressedTarget != null) {
                isClickOnPressed = currentHits.Any(
                    t =>
                        ReferenceEquals(t, _pressedTarget)                                       ||
                        (_pressedElement != null && ReferenceEquals(t.Element, _pressedElement)) ||
                        (_pressedBounds.HasValue && t.GlobalBounds.Equals(_pressedBounds.Value))
                );

                if (!isClickOnPressed && _pressedBounds.HasValue) {
                    var b = _pressedBounds.Value;

                    isClickOnPressed = m.Position.X >= b.LowerX && m.Position.X < b.HigherX &&
                        m.Position.Y                >= b.LowerY && m.Position.Y < b.HigherY;
                }
            }

            if (isClickOnPressed) {
                var clickButton = _pressedButton != MouseButton.RELEASE ? _pressedButton : m.Button;

                var clickTargets = currentHits.Count > 0
                    ? currentHits
                    : _pressedTarget != null
                        ? [_pressedTarget]
                        : currentHits;

                for (var i = 0; i < clickTargets.Count; i++)
                    if (clickTargets[i].Element is IFocusableElement { CanReceiveFocus: true, IsFocusable: true } focusable) {
                        KeyboardDispatcher?.SetFocus(focusable);

                        break;
                    }

                foreach (var target in clickTargets) {
                    var localPos = m.Position - target.LocalOrigin;

                    var clickArgs = new ElementMouseEventArgs(
                        clickButton,
                        m.Position,
                        localPos,
                        m.Modifiers,
                        false,
                        false,
                        true,
                        false,
                        true,
                        target.Element
                    );

                    target.OnClick?.Invoke(clickArgs);

                    if (clickArgs.Handled)
                        break;
                }
            }

            _pressedTarget  = null;
            _pressedBounds  = null;
            _pressedElement = null;
            _pressedButton  = MouseButton.RELEASE;
            visualChanged   = true;
        }

        // 5. Process Wheel Scroll
        if (m.Button is MouseButton.WHEEL_UP or MouseButton.WHEEL_DOWN)
            foreach (var target in currentHits) {
                var localPos = m.Position - target.LocalOrigin;

                var scrollArgs = new ElementMouseEventArgs(
                    m.Button,
                    m.Position,
                    localPos,
                    m.Modifiers,
                    false,
                    false,
                    false,
                    false,
                    true,
                    target.Element
                );

                target.OnScroll?.Invoke(scrollArgs);

                if (scrollArgs.Handled) {
                    visualChanged = true;

                    break;
                }
            }

        if (visualChanged)
            VisualStateChanged?.Invoke();
    }

    /// <summary>
    ///     Re-synchronizes <c>IsHovered</c> states against <paramref name="hitMap" /> at
    ///     <paramref name="position" />
    ///     after a view re-render without dispatching click or enter/leave callbacks.
    /// </summary>
    /// <returns><c>true</c> if any target's hover state changed.</returns>
    public bool RefreshHover(HitMap? hitMap, Point2D position) {
        if (hitMap == null)
            return false;

        var currentHits   = hitMap.HitTest(position);
        var visualChanged = false;

        for (var i = _lastHoveredTargets.Count - 1; i >= 0; i--) {
            var prev = _lastHoveredTargets[i];

            var stillSameTarget = currentHits.Any(
                curr =>
                    ReferenceEquals(curr, prev) ||
                    (curr.Element != null && prev.Element != null && ReferenceEquals(curr.Element, prev.Element))
            );

            if (!stillSameTarget && (prev.IsHovered?.Get() ?? false)) {
                prev.IsHovered?.Set(false);
                visualChanged = true;
            }
        }

        for (var i = 0; i < currentHits.Count; i++) {
            var curr    = currentHits[i];
            var hadFlag = curr.IsHovered?.Get() ?? false;

            if (!hadFlag && curr.IsHovered.HasValue) {
                curr.IsHovered.Value.Set(true);
                visualChanged = true;
            }
        }

        _lastHoveredTargets.Clear();
        _lastHoveredTargets.AddRange(currentHits);

        if (visualChanged)
            VisualStateChanged?.Invoke();

        return visualChanged;
    }

    /// <summary>
    ///     Resets all internal state (hovered targets and pressed target).
    /// </summary>
    public void Reset() {
        foreach (var target in _lastHoveredTargets) {
            target.IsHovered?.Set(false);
            target.IsPressed?.Set(false);
        }

        _pressedTarget?.IsPressed?.Set(false);
        _lastHoveredTargets.Clear();
        _pressedTarget  = null;
        _pressedBounds  = null;
        _pressedElement = null;
        _pressedButton  = MouseButton.RELEASE;
    }
}