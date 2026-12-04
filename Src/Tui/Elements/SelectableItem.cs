// NeoKolors
// Copyright (c) krystof 2026

using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Universal wrapper that adapts any arbitrary <see cref="IElement" /> into a selectable,
///     highlightable item within selection lists and focus groups.
///     Carries strictly state and autonomous styling without forcing any indicator glyphs or
///     layout padding.
/// </summary>
public class SelectableItem : IElementContainer, ISelectableElement, IFocusableElement {
    private readonly Signal<bool> _isSelected    = new(false);
    private readonly Signal<bool> _isHighlighted = new(false);
    private readonly Signal<bool> _isFocused     = new(false);

    /// <summary>The visual element hosted within this selectable item.</summary>
    public Bindable<IElement> Content { get; init; }

    /// <summary>Reactive state tracking whether this item is currently selected.</summary>
    public Bindable<bool> IsSelected {
        get => _isSelected;
        init => _isSelected.Value = value.AsT;
    }

    /// <summary>Reactive state tracking whether this item is currently highlighted / hovered.</summary>
    public Bindable<bool> IsHighlighted {
        get => _isHighlighted;
        init => _isHighlighted.Value = value.AsT;
    }

    /// <summary>Whether this item accepts user interaction.</summary>
    public Bindable<bool> IsEnabled { get; init; }

    /// <summary>Optional style applied to the content when idle.</summary>
    public Bindable<NKStyle?> NormalStyle { get; init; } = default;

    /// <summary>Optional style applied to the content when highlighted or focused.</summary>
    public Bindable<NKStyle?> HighlightStyle { get; init; } = new NKStyle(NKColor.White, NKColor.FromRgb(35, 95, 175));

    /// <summary>Optional style applied to the content when selected.</summary>
    public Bindable<NKStyle?> SelectedStyle { get; init; } = new NKStyle(NKColor.Cyan, styles: NKTextStyles.BOLD);

    /// <summary>
    ///     Whether highlighting or focusing this item automatically focuses an inner
    ///     focusable child.
    /// </summary>
    public Bindable<bool> AutoFocusChild { get; init; } = true;

    /// <summary>Callback invoked whenever the highlight state changes.</summary>
    public Action<bool>? OnHighlightChanged { get; set; }

    /// <summary>Callback invoked whenever the selection state changes.</summary>
    public Action<bool>? OnSelectionChanged { get; set; }

    /// <summary>Callback invoked when this item is clicked or activated.</summary>
    public Action? OnClick { get; set; }

    // IHighlightableElement & ISelectableElement implementations
    bool IHighlightableElement.IsHighlighted => _isHighlighted.Value;

    bool ISelectableElement.IsSelected => _isSelected.Value;

    // IFocusableElement implementation
    public bool HasFocus        => _isFocused.Value || Content.AsT is IFocusableElement { HasFocus: true };
    public bool IsFocusable     => IsEnabled.AsT;
    public int  TabIndex        { get; init; } = 0;
    public bool CanReceiveFocus => IsEnabled.AsT;

    public SelectableItem(
        IElement      content,
        Action<bool>? onHighlightChanged = null,
        Action<bool>? onSelectionChanged = null,
        Action?       onClick            = null,
        bool          isSelected         = false,
        bool          isEnabled          = true
    ) {
        Content            = content ?? throw new ArgumentNullException(nameof(content));
        OnHighlightChanged = onHighlightChanged;
        OnSelectionChanged = onSelectionChanged;
        OnClick            = onClick;
        _isSelected.Value  = isSelected;
        IsEnabled          = isEnabled;
    }

    /// <inheritdoc />
    public void SetHighlighted(bool highlighted) {
        if (_isHighlighted.Value == highlighted)
            return;

        _isHighlighted.Value = highlighted;
        OnHighlightChanged?.Invoke(highlighted);

        var child = Content.AsT;

        if (child is IHighlightableElement h)
            h.SetHighlighted(highlighted);

        if (AutoFocusChild.AsT && child is IFocusableElement f) {
            if (highlighted)
                f.Focus();
            else
                f.Blur();
        }
    }

    /// <inheritdoc />
    public void SetSelected(bool selected) {
        if (_isSelected.Value == selected)
            return;

        _isSelected.Value = selected;
        OnSelectionChanged?.Invoke(selected);

        var child = Content.AsT;

        if (child is ISelectableElement s)
            s.SetSelected(selected);
    }

    /// <inheritdoc />
    public void Focus() {
        if (!IsEnabled.AsT)
            return;

        _isFocused.Value = true;
        SetHighlighted(true);
    }

    /// <inheritdoc />
    public void Blur() {
        _isFocused.Value = false;
        SetHighlighted(false);
    }

    /// <inheritdoc />
    public bool HandleKey(KeyEventArgs args) {
        if (!IsEnabled.AsT || args.Up)
            return false;

        var child = Content.AsT;

        if (child is IFocusableElement f && f.HandleKey(args))
            return true;

        if (args.Key is KeyCode.SPACE or KeyCode.ENTER) {
            SetSelected(!_isSelected.Value);
            OnClick?.Invoke();

            return true;
        }

        return false;
    }

    public Size2D Measure(LayoutContext context) => Content.AsT?.Measure(context) ?? Size2D.Zero;

    public void Render(RenderContext context, Size2D parent) {
        if (parent.X <= 0 || parent.Y <= 0)
            return;

        var isEnabled     = IsEnabled.AsT;
        var isHighlighted = isEnabled && _isHighlighted.Value;
        var isSelected    = isEnabled && _isSelected.Value;

        var effectiveStyle = !isEnabled
            ? NormalStyle.AsT
            : isHighlighted
                ? HighlightStyle.AsT ?? NormalStyle.AsT
                : isSelected
                    ? SelectedStyle.AsT ?? NormalStyle.AsT
                    : NormalStyle.AsT;

        if (effectiveStyle is { BColor.IsDefault: false, BColor.IsInherit: false })
            context.DrawRect(new AnsiChar(' ', effectiveStyle.Value), 0, 0, parent.X, parent.Y, 0);

        // Register hit target for pointer interactions
        if (isEnabled)
            context.RegisterHitTarget(
                this,
                new Rect2D(0, 0, parent.X, parent.Y),
                HitTestBehavior.OPAQUE,
                _ => {
                    SetSelected(!_isSelected.Value);
                    OnClick?.Invoke();
                },
                _ => SetHighlighted(true),
                _ => SetHighlighted(false)
            );

        var child = Content.AsT;

        if (child != null) {
            if (effectiveStyle.HasValue)
                using (context.PushStyle(effectiveStyle.Value)) {
                    child.Render(context, parent);
                }
            else
                child.Render(context, parent);
        }
    }

    public IEnumerable<IElement> GetChildren() {
        var c = Content.AsT;

        if (c != null)
            yield return c;
    }
}