// NeoKolors
// Copyright (c) krystof 2026

using Metriks;
using NeoKolors.Common;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     A container element that hosts a primary child element in the normal layout flow and
///     renders an elevated floating popup or modal dialog overlay when active (
///     <see cref="IsOpen" /> is true).
/// </summary>
public class Popup : IElementContainer {
    private readonly Signal<bool> _isOpen = new(false);

    /// <summary>The base child element rendered in the normal layout flow.</summary>
    public required Bindable<IElement> Child { get; init; }

    /// <summary>The popup or modal dialog element rendered as an elevated overlay when active.</summary>
    public Bindable<IElement?> PopupElement { get; init; } = default;

    /// <inheritdoc />
    public IEnumerable<IElement> GetChildren() {
        var child = Child.AsT;

        if (child != null)
            yield return child;

        if (IsOpen.AsT) {
            var popup = PopupElement.AsT;

            if (popup != null)
                yield return popup;
        }
    }

    /// <summary>Whether the popup overlay is active and visible.</summary>
    public Bindable<bool> IsOpen {
        get => _isOpen;
        init => _isOpen = value.Value as Signal<bool> ?? new Signal<bool>(value.AsT);
    }

    /// <summary>Positioning strategy for the popup overlay.</summary>
    public Bindable<PopupPlacement> Placement { get; init; } = PopupPlacement.CENTER;

    /// <summary>
    ///     Explicit screen coordinates used when <see cref="Placement" /> is
    ///     <see cref="PopupPlacement.MANUAL" />.
    /// </summary>
    public Bindable<Point2D> Position { get; init; } = Point2D.Zero;

    /// <summary>Additional relative coordinate offset applied to the computed popup position.</summary>
    public Bindable<Point2D> Offset { get; init; } = Point2D.Zero;

    /// <summary>
    ///     When true, intercepts all mouse events outside the popup using an opaque backdrop hit
    ///     target,
    ///     preventing interaction with underlying elements.
    /// </summary>
    public Bindable<bool> IsModal { get; init; } = true;

    /// <summary>
    ///     Whether to dim the background canvas with a shaded scrim overlay when the popup is
    ///     open.
    /// </summary>
    public Bindable<bool> DimBackground { get; init; } = true;

    /// <summary>Backdrop effect style applied when the background is dimmed.</summary>
    public Bindable<PopupBackdropEffect> BackdropEffect { get; init; } = PopupBackdropEffect.DIM;

    /// <summary>
    ///     Luminance multiplier applied to background colors when
    ///     <see cref="BackdropEffect" /> is <see cref="PopupBackdropEffect.DIM" /> or
    ///     <see cref="PopupBackdropEffect.DITHER" />. Defaults to 0.35f.
    /// </summary>
    public Bindable<float> DimFactor { get; init; } = 0.35f;

    /// <summary>
    ///     Whether to resolve 16/256 palette colors to RGB and scale them smoothly in
    ///     TrueColor. Defaults to true.
    /// </summary>
    public Bindable<bool> DimPaletteAsRgb { get; init; } = true;

    /// <summary>
    ///     Custom color used for the background scrim fill. Defaults to dark translucent
    ///     black.
    /// </summary>
    public Bindable<NKColor?> ScrimColor { get; init; } = default;

    /// <summary>Character character cell fill used for the background scrim.</summary>
    public Bindable<char> ScrimChar { get; init; } = ' ';

    /// <summary>Whether clicking outside the popup window dismisses it.</summary>
    public Bindable<bool> CloseOnClickOutside { get; init; } = false;

    /// <summary>
    ///     Base elevation z-index layer for the popup overlay. Defaults to
    ///     <see cref="ZLayers.MODAL" /> (20,000).
    /// </summary>
    public Bindable<int> ZIndex { get; init; } = ZLayers.MODAL;

    /// <summary>Optional callback invoked when the popup is dismissed or closed.</summary>
    public Bindable<Action?> OnClose { get; init; } = default;

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    public Popup(
        IElement                       child,
        IElement?                      popup               = null,
        Bindable<bool>?                isOpen              = null,
        Bindable<PopupPlacement>?      placement           = null,
        Bindable<bool>?                isModal             = null,
        Bindable<bool>?                dimBackground       = null,
        Bindable<bool>?                closeOnClickOutside = null,
        Action?                        onClose             = null,
        Bindable<PopupBackdropEffect>? backdropEffect      = null,
        Bindable<float>?               dimFactor           = null,
        Bindable<bool>?                dimPaletteAsRgb     = null
    ) {
        Child        = child ?? throw new ArgumentNullException(nameof(child));
        PopupElement = popup;

        if (isOpen.HasValue)
            IsOpen = isOpen.Value;

        if (placement.HasValue)
            Placement = placement.Value;

        if (isModal.HasValue)
            IsModal = isModal.Value;

        if (dimBackground.HasValue)
            DimBackground = dimBackground.Value;

        if (closeOnClickOutside.HasValue)
            CloseOnClickOutside = closeOnClickOutside.Value;

        if (onClose is not null)
            OnClose = onClose;

        if (backdropEffect.HasValue)
            BackdropEffect = backdropEffect.Value;

        if (dimFactor.HasValue)
            DimFactor = dimFactor.Value;

        if (dimPaletteAsRgb.HasValue)
            DimPaletteAsRgb = dimPaletteAsRgb.Value;
    }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    public Popup(
        Bindable<IElement>             child,
        Bindable<IElement?>            popup               = default,
        Bindable<bool>?                isOpen              = null,
        Bindable<PopupPlacement>?      placement           = null,
        Bindable<Point2D>?             position            = null,
        Bindable<Point2D>?             offset              = null,
        Bindable<bool>?                isModal             = null,
        Bindable<bool>?                dimBackground       = null,
        Bindable<NKColor?>?            scrimColor          = null,
        Bindable<char>?                scrimChar           = null,
        Bindable<bool>?                closeOnClickOutside = null,
        Bindable<int>?                 zIndex              = null,
        Bindable<Action?>?             onClose             = null,
        Bindable<PopupBackdropEffect>? backdropEffect      = null,
        Bindable<float>?               dimFactor           = null,
        Bindable<bool>?                dimPaletteAsRgb     = null
    ) {
        Child        = child;
        PopupElement = popup;

        if (isOpen.HasValue)
            IsOpen = isOpen.Value;

        if (placement.HasValue)
            Placement = placement.Value;

        if (position.HasValue)
            Position = position.Value;

        if (offset.HasValue)
            Offset = offset.Value;

        if (isModal.HasValue)
            IsModal = isModal.Value;

        if (dimBackground.HasValue)
            DimBackground = dimBackground.Value;

        if (scrimColor.HasValue)
            ScrimColor = scrimColor.Value;

        if (scrimChar.HasValue)
            ScrimChar = scrimChar.Value;

        if (closeOnClickOutside.HasValue)
            CloseOnClickOutside = closeOnClickOutside.Value;

        if (zIndex.HasValue)
            ZIndex = zIndex.Value;

        if (onClose.HasValue)
            OnClose = onClose.Value;

        if (backdropEffect.HasValue)
            BackdropEffect = backdropEffect.Value;

        if (dimFactor.HasValue)
            DimFactor = dimFactor.Value;

        if (dimPaletteAsRgb.HasValue)
            DimPaletteAsRgb = dimPaletteAsRgb.Value;
    }

    /// <summary>Opens the popup overlay.</summary>
    public void Open() => _isOpen.Value = true;

    /// <summary>Closes the popup overlay and invokes <see cref="OnClose" />.</summary>
    public void Close() {
        _isOpen.Value = false;
        OnClose.AsT?.Invoke();
    }

    /// <summary>Toggles the popup overlay visibility.</summary>
    public void Toggle() {
        if (_isOpen.Value)
            Close();
        else
            Open();
    }

    public Size2D Measure(LayoutContext context) => Child.AsT?.Measure(context) ?? Size2D.Zero;

    public void Render(RenderContext context, Size2D parent) {
        var child = Child.AsT;

        if (child is null)
            return;

        // 1. Render primary child in normal layout flow
        child.Render(context, parent);

        // 2. If active, render the popup overlay
        if (IsOpen.AsT) {
            var popup = PopupElement.AsT;

            if (popup is null)
                return;

            RenderPopupOverlay(context, parent, popup);
        }
    }

    private void RenderPopupOverlay(RenderContext context, Size2D parent, IElement popup) {
        var globalAnchor = context.ToCanvas(Point2D.Zero);
        var canvasW      = context.CanvasWidth;
        var canvasH      = context.CanvasHeight;
        var zIndex       = ZIndex.AsT;

        using (context.PushGlobal())
        using (context.PushZIndex(zIndex)) {
            // 1. Dim background with scrim if enabled
            if (DimBackground.AsT && canvasW > 0 && canvasH > 0) {
                var effect          = BackdropEffect.AsT;
                var factor          = DimFactor.AsT;
                var scrimColor      = ScrimColor.AsT ?? NKColor.FromRgb(10, 10, 16);
                var scrimChar       = ScrimChar.AsT == ' ' && effect == PopupBackdropEffect.DITHER ? '░' : ScrimChar.AsT;
                var dimPaletteAsRgb = DimPaletteAsRgb.AsT;

                context.Dim(new Rect2D(0, 0, canvasW, canvasH), factor, scrimColor, effect, scrimChar, dimPaletteAsRgb);
            }

            // 2. Backdrop hit interception
            var isModal        = IsModal.AsT;
            var closeOnOutside = CloseOnClickOutside.AsT;

            if (isModal || closeOnOutside)
                context.RegisterHitTarget(
                    this,
                    new Rect2D(0, 0, canvasW, canvasH),
                    isModal ? HitTestBehavior.OPAQUE : HitTestBehavior.TRANSLUCENT,
                    _ => {
                        if (closeOnOutside)
                            Close();
                    }
                );

            // 3. Measure popup element
            var popupDesired = popup.Measure(new LayoutContext(new Size2D(canvasW, canvasH), context.Size));
            var popupW       = Math.Clamp(popupDesired.X, 1, canvasW);
            var popupH       = Math.Clamp(popupDesired.Y, 1, canvasH);

            var offset    = Offset.AsT;
            var placement = Placement.AsT;
            int popupX, popupY;

            switch (placement) {
                case PopupPlacement.TOP_CENTER:
                    popupX = Math.Max(0, (canvasW - popupW) / 2) + offset.X;
                    popupY = Math.Max(0, offset.Y);

                    break;

                case PopupPlacement.BOTTOM_CENTER:
                    popupX = Math.Max(0, (canvasW - popupW) / 2) + offset.X;
                    popupY = Math.Max(0, canvasH - popupH + offset.Y);

                    break;

                case PopupPlacement.ANCHOR:
                    var roomBelow = canvasH        - (globalAnchor.Y + parent.Y + offset.Y);
                    var roomAbove = globalAnchor.Y - offset.Y;

                    popupY = roomBelow >= popupH
                        ? globalAnchor.Y + parent.Y + offset.Y
                        : roomAbove >= popupH || roomAbove >= roomBelow
                            ? Math.Max(0, globalAnchor.Y - offset.Y - popupH)
                            : globalAnchor.Y + parent.Y + offset.Y;

                    popupX = globalAnchor.X + offset.X;

                    break;

                case PopupPlacement.MANUAL:
                    popupX = Position.AsT.X + offset.X;
                    popupY = Position.AsT.Y + offset.Y;

                    break;

                case PopupPlacement.CENTER:
                default:
                    popupX = Math.Max(0, (canvasW - popupW) / 2) + offset.X;
                    popupY = Math.Max(0, (canvasH - popupH) / 2) + offset.Y;

                    break;
            }

            // Screen boundary clamping
            popupX = Math.Clamp(popupX, 0, Math.Max(0, canvasW - popupW));
            popupY = Math.Clamp(popupY, 0, Math.Max(0, canvasH - popupH));

            // 4. Render popup with elevated ZIndex above backdrop
            using (context.PushZIndex(zIndex + 1))
            using (context.PushOffset(new Point2D(popupX, popupY))) {
                if (popup is PopupWindow window)
                    window.RenderMeasured(context, new Size2D(popupW, popupH));
                else
                    popup.Render(context, new Size2D(popupW, popupH));
            }
        }
    }
}