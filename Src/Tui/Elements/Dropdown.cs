// NeoKolors
// Copyright (c) krystof 2026

using Metriks;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     A dropdown container element that hosts a trigger child in the normal layout flow and
///     renders a floating menu child element at an elevated z-layer when active (
///     <see cref="IsOpen" /> is true).
/// </summary>
public class Dropdown : IElementContainer {
    private readonly Signal<bool> _isOpen = new(false);

    /// <summary>
    ///     The base trigger element rendered in the normal layout flow (e.g. a
    ///     <see cref="DropdownButton" />).
    /// </summary>
    public required Bindable<IElement> Child { get; init; }

    /// <summary>
    ///     The dropdown/menu child element rendered as an elevated floating overlay when
    ///     active.
    /// </summary>
    public required Bindable<IElement> Menu { get; init; }

    /// <inheritdoc />
    public IEnumerable<IElement> GetChildren() {
        var child = Child.AsT;

        if (child != null)
            yield return child;

        if (IsOpen.AsT) {
            var menu = Menu.AsT;

            if (menu != null)
                yield return menu;
        }
    }

    /// <summary>Whether the dropdown menu overlay is active and visible.</summary>
    public Bindable<bool> IsOpen {
        get => _isOpen;
        init => _isOpen = value.Value as Signal<bool> ?? new Signal<bool>(value.AsT);
    }

    /// <summary>Whether clicking outside the menu dismisses it. Default is true.</summary>
    public Bindable<bool> CloseOnClickOutside { get; init; } = true;

    /// <summary>Vertical pixel gap between the trigger child and the menu overlay.</summary>
    public Bindable<int> Offset { get; init; } = 0;

    /// <summary>
    ///     Elevation layer for the menu overlay. Defaults to <see cref="ZLayers.POPUP" />
    ///     (10,000).
    /// </summary>
    public Bindable<int> ZIndex { get; init; } = ZLayers.POPUP;

    /// <summary>Optional callback invoked when the dropdown menu is closed or dismissed.</summary>
    public Bindable<Action?> OnClose { get; init; } = default;

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    public Dropdown(IElement child, IElement menu, Bindable<bool>? isOpen = null, Bindable<Action?>? onClose = null) {
        Child = child ?? throw new ArgumentNullException(nameof(child));
        Menu  = menu  ?? throw new ArgumentNullException(nameof(menu));

        if (isOpen.HasValue)
            IsOpen = isOpen.Value;
        else if (child is DropdownButton btn)
            IsOpen = btn.IsOpen;

        if (onClose.HasValue)
            OnClose = onClose.Value;
    }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    public Dropdown(
        Bindable<IElement> child,
        Bindable<IElement> menu,
        Bindable<bool>?    isOpen              = null,
        Bindable<bool>?    closeOnClickOutside = null,
        Bindable<int>?     offset              = null,
        Bindable<int>?     zIndex              = null,
        Bindable<Action?>? onClose             = null
    ) {
        Child = child;
        Menu  = menu;

        if (isOpen.HasValue)
            IsOpen = isOpen.Value;
        else if (child.Value is DropdownButton btn)
            IsOpen = btn.IsOpen;

        if (closeOnClickOutside.HasValue)
            CloseOnClickOutside = closeOnClickOutside.Value;

        if (offset.HasValue)
            Offset = offset.Value;

        if (zIndex.HasValue)
            ZIndex = zIndex.Value;

        if (onClose.HasValue)
            OnClose = onClose.Value;
    }

    public Size2D Measure(LayoutContext context) => Child.AsT?.Measure(context) ?? Size2D.Zero;

    public void Render(RenderContext context, Size2D parent) {
        var child = Child.AsT;

        if (child is null)
            return;

        // 1. Render Child in the regular layout flow
        child.Render(context, parent);

        // 2. If active (IsOpen == true), render Menu as an elevated dropdown overlay
        if (IsOpen.AsT) {
            var menu = Menu.AsT;

            if (menu is null)
                return;

            RenderMenuOverlay(context, parent, menu);
        }
    }

    private void RenderMenuOverlay(RenderContext context, Size2D parent, IElement menu) {
        // Measure menu overlay to determine natural size
        var menuDesired = menu.Measure(new LayoutContext(new Size2D(context.CanvasWidth, context.CanvasHeight), context.Size));
        var menuW       = Math.Max(parent.X, menuDesired.X);
        var menuH       = Math.Max(1,        menuDesired.Y);

        var globalAnchor = context.ToCanvas(Point2D.Zero);
        var offset       = Offset.AsT;

        var roomBelow = context.CanvasHeight - (globalAnchor.Y + parent.Y + offset);
        var roomAbove = globalAnchor.Y       - offset;

        // Anchor below if room permits or if lower half has more room; otherwise flip above
        var menuY = roomBelow >= menuH
            ? globalAnchor.Y + parent.Y + offset
            : roomAbove >= menuH || roomAbove >= roomBelow
                ? Math.Max(0, globalAnchor.Y - offset - menuH)
                : globalAnchor.Y + parent.Y + offset;

        var menuX = Math.Clamp(globalAnchor.X, 0, Math.Max(0, context.CanvasWidth - menuW));

        var zIndex = ZIndex.AsT;

        using (context.PushGlobal())
        using (context.PushZIndex(zIndex)) {
            // Dismissal backdrop on outside click
            if (CloseOnClickOutside.AsT)
                context.RegisterHitTarget(
                    "Dropdown_Backdrop",
                    new Rect2D(0, 0, context.CanvasWidth, context.CanvasHeight),
                    HitTestBehavior.TRANSLUCENT,
                    _ => Close()
                );

            // Render menu overlay at target coordinates
            using (context.PushOffset(new Point2D(menuX, menuY))) {
                menu.Render(context, new Size2D(menuW, menuH));
            }
        }
    }

    /// <summary>Opens the dropdown menu.</summary>
    public void Open() => _isOpen.Value = true;

    /// <summary>Closes the dropdown menu.</summary>
    public void Close() {
        _isOpen.Value = false;
        OnClose.AsT?.Invoke();
    }

    /// <summary>Toggles the open/closed state of the dropdown menu.</summary>
    public void Toggle() => _isOpen.Value = !_isOpen.Value;
}