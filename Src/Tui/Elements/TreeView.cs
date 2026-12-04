// NeoKolors
// Copyright (c) 2026 KryKom

using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     A declarative, interactive hierarchical tree view element supporting
///     expandable/collapsible branches,
///     box-drawing tree connectors, keyboard navigation, mouse hover/click/scroll, and
///     external declarative state bindings.
/// </summary>
/// <typeparam name="T">The underlying data type stored in each tree node.</typeparam>
public class TreeView<T> : IFocusableElement {
    private readonly struct FlatNode(
        TreeViewItem<T> item,
        int             depth,
        int             parentIndex,
        bool            isLastSibling,
        ulong           ancestorLastMask
    ) {
        public TreeViewItem<T> Item             { get; } = item;
        public int             Depth            { get; } = depth;
        public int             ParentIndex      { get; } = parentIndex;
        public bool            IsLastSibling    { get; } = isLastSibling;
        public ulong           AncestorLastMask { get; } = ancestorLastMask;
    }

    private readonly Signal<int>    _activeIndex;
    private readonly Signal<int>    _scrollOffset;
    private readonly Signal<bool>   _isFocused;
    private readonly Signal<T?>     _selectedValue;
    private readonly List<FlatNode> _flatNodes     = [];
    private readonly List<object>   _rowHitTargets = [];

    private int  _hoveredRow      = -1;
    private int  _lastVisibleRows = 10;
    private bool _needsEnsureVisible;

    /// <summary>Gets or sets the root nodes displayed in this tree view.</summary>
    public Bindable<IReadOnlyList<TreeViewItem<T>>> Roots { get; init; }

    /// <summary>Gets or sets the visual style configuration for the tree view.</summary>
    public Bindable<TreeViewStyle> Style { get; init; } = TreeViewStyle.Default;

    /// <summary>Gets or sets sizing constraints applied to this tree view.</summary>
    public Bindable<Sizing> Sizing { get; init; } = default;

    /// <summary>Gets or sets the active cursor index within the flattened visible nodes.</summary>
    public Bindable<int> ActiveIndex {
        get => _activeIndex;
        init => _activeIndex = value.Value as Signal<int> ?? new Signal<int>(Math.Max(0, value.AsT));
    }

    /// <summary>Gets or sets the vertical scroll offset (index of the top visible row).</summary>
    public Bindable<int> ScrollOffset {
        get => _scrollOffset;
        init => _scrollOffset = value.Value as Signal<int> ?? new Signal<int>(Math.Max(0, value.AsT));
    }

    /// <summary>Gets or sets the reactive keyboard focus state.</summary>
    public Bindable<bool> IsFocused {
        get => _isFocused;
        init => _isFocused = value.Value as Signal<bool> ?? new Signal<bool>(value.AsT);
    }

    /// <summary>Gets or sets the selected node value.</summary>
    public Bindable<T?> SelectedValue {
        get => _selectedValue;
        init => _selectedValue = value.Value as Signal<T?> ?? new Signal<T?>(value.AsT);
    }

    /// <summary>Gets or sets whether this tree view can receive keyboard focus. Default is true.</summary>
    public Bindable<bool> IsFocusable { get; init; } = true;

    /// <summary>Gets or sets whether interaction is enabled. Default is true.</summary>
    public Bindable<bool> IsEnabled { get; init; } = true;

    /// <summary>Gets or sets the tab navigation order index. Default is 0.</summary>
    public Bindable<int> TabIndex { get; init; } = 0;

    /// <summary>
    ///     Gets or sets whether clicking a branch row toggles its expanded state. Default is
    ///     true.
    /// </summary>
    public Bindable<bool> ToggleBranchOnClick { get; init; } = true;

    /// <summary>
    ///     Gets or sets whether Up/Down navigation wraps around the start/end of visible
    ///     rows. Default is false.
    /// </summary>
    public Bindable<bool> WrapNavigation { get; init; } = false;

    /// <summary>
    ///     Gets or sets whether navigating rows via Up/Down automatically updates selection
    ///     for leaf nodes.
    /// </summary>
    public Bindable<bool> SelectOnMove { get; init; } = false;

    /// <summary>Gets or sets the number of rows scrolled per mouse wheel notch. Default is 3.</summary>
    public Bindable<int> WheelDelta { get; init; } = 3;

    /// <summary>Optional external predicate determining whether a branch node is expanded.</summary>
    public Func<TreeViewItem<T>, bool>? IsItemExpanded { get; init; }

    /// <summary>Optional external predicate determining whether a node is selected.</summary>
    public Func<TreeViewItem<T>, bool>? IsItemSelected { get; init; }

    /// <summary>Callback invoked when a branch node is expanded or collapsed.</summary>
    public Action<TreeViewItem<T>, bool>? OnBranchToggled { get; init; }

    /// <summary>Callback invoked when the selected node changes.</summary>
    public Action<TreeViewItem<T>>? OnSelectionChanged { get; init; }

    /// <summary>Callback invoked when a leaf node is activated (via Enter/Space or click).</summary>
    public Action<TreeViewItem<T>>? OnItemActivated { get; init; }

    /// <summary>Callback invoked when scroll offset changes.</summary>
    public Action<int>? OnScrollChanged { get; init; }

    /// <summary>Callback invoked when focus changes.</summary>
    public Action<bool>? OnFocusChanged { get; init; }

    /// <inheritdoc />
    public bool HasFocus => _isFocused.Value;

    bool IFocusableElement.IsFocusable     => IsFocusable.AsT && IsEnabled.AsT;
    int IFocusableElement. TabIndex        => TabIndex.AsT;
    bool IFocusableElement.CanReceiveFocus => IsFocusable.AsT && IsEnabled.AsT;

    public TreeView(
        Bindable<IReadOnlyList<TreeViewItem<T>>> roots              = default,
        TreeViewStyle?                           style              = null,
        Bindable<int>?                           activeIndex        = null,
        Bindable<int>?                           scrollOffset       = null,
        Bindable<bool>?                          isFocused          = null,
        Bindable<T?>?                            selectedValue      = null,
        Func<TreeViewItem<T>, bool>?             isItemExpanded     = null,
        Func<TreeViewItem<T>, bool>?             isItemSelected     = null,
        Action<TreeViewItem<T>, bool>?           onBranchToggled    = null,
        Action<TreeViewItem<T>>?                 onSelectionChanged = null,
        Action<TreeViewItem<T>>?                 onItemActivated    = null
    ) {
        Roots = roots.Value is not null ? roots : Array.Empty<TreeViewItem<T>>();

        _activeIndex = activeIndex.HasValue
            ? activeIndex.Value.Value as Signal<int> ?? new Signal<int>(Math.Max(0, activeIndex.Value.AsT))
            : new Signal<int>(0);

        _scrollOffset = scrollOffset.HasValue
            ? scrollOffset.Value.Value as Signal<int> ?? new Signal<int>(Math.Max(0, scrollOffset.Value.AsT))
            : new Signal<int>(0);

        _isFocused = isFocused.HasValue
            ? isFocused.Value.Value as Signal<bool> ?? new Signal<bool>(isFocused.Value.AsT)
            : new Signal<bool>(false);

        _selectedValue = selectedValue.HasValue
            ? selectedValue.Value.Value as Signal<T?> ?? new Signal<T?>(selectedValue.Value.AsT)
            : new Signal<T?>(default);

        if (style != null)
            Style = style;

        IsItemExpanded     = isItemExpanded;
        IsItemSelected     = isItemSelected;
        OnBranchToggled    = onBranchToggled;
        OnSelectionChanged = onSelectionChanged;
        OnItemActivated    = onItemActivated;
    }

    /// <inheritdoc />
    public void Focus() {
        if (!IsEnabled.AsT || !IsFocusable.AsT)
            return;

        if (!_isFocused.Value) {
            _isFocused.Value = true;
            OnFocusChanged?.Invoke(true);
        }
    }

    /// <inheritdoc />
    public void Blur() {
        if (_isFocused.Value) {
            _isFocused.Value = false;
            OnFocusChanged?.Invoke(false);
        }
    }

    /// <inheritdoc />
    public bool HandleKey(KeyEventArgs args) {
        if (!IsEnabled.AsT || !IsFocused.AsT || args.Up)
            return false;

        RebuildFlatList();
        var count = _flatNodes.Count;

        if (count == 0)
            return false;

        var active = Math.Clamp(_activeIndex.Value, 0, count - 1);
        var node   = _flatNodes[active];

        switch (args.Key) {
            case KeyCode.ARROW_UP:
                MoveCursor(active - 1, count);

                return true;

            case KeyCode.ARROW_DOWN:
                MoveCursor(active + 1, count);

                return true;

            case KeyCode.PAGE_UP:
                MoveCursor(Math.Max(0, active - Math.Max(1, _lastVisibleRows - 1)), count);

                return true;

            case KeyCode.PAGE_DOWN:
                MoveCursor(Math.Min(count - 1, active + Math.Max(1, _lastVisibleRows - 1)), count);

                return true;

            case KeyCode.HOME:
                MoveCursor(0, count);

                return true;

            case KeyCode.END:
                MoveCursor(count - 1, count);

                return true;

            case KeyCode.ARROW_RIGHT: {
                if (node.Item.IsBranch) {
                    if (!ResolveExpanded(node.Item)) {
                        SetExpanded(node.Item, true);
                    }
                    else if (node.Item.HasChildren) {
                        RebuildFlatList();

                        if (active + 1 < _flatNodes.Count)
                            MoveCursor(active + 1, _flatNodes.Count);
                    }

                    return true;
                }

                return false;
            }

            case KeyCode.ARROW_LEFT: {
                if (node.Item.IsBranch && ResolveExpanded(node.Item)) {
                    SetExpanded(node.Item, false);

                    return true;
                }

                if (node.ParentIndex >= 0 && node.ParentIndex < count) {
                    MoveCursor(node.ParentIndex, count);

                    return true;
                }

                return false;
            }

            case KeyCode.ENTER:
            case KeyCode.SPACE: {
                ActivateNode(node.Item);

                return true;
            }

            default: return false;
        }
    }

    private void MoveCursor(int nextIndex, int count) {
        if (count == 0)
            return;

        if (WrapNavigation.AsT)
            nextIndex = (nextIndex % count + count) % count;
        else
            nextIndex = Math.Clamp(nextIndex, 0, count - 1);

        _activeIndex.Value  = nextIndex;
        _needsEnsureVisible = true;
        EnsureVisible(nextIndex, count, _lastVisibleRows);

        if (SelectOnMove.AsT && nextIndex >= 0 && nextIndex < _flatNodes.Count) {
            var item = _flatNodes[nextIndex].Item;

            if (item.IsEnabled && !item.IsBranch)
                SelectItem(item);
        }
    }

    private void EnsureVisible(int index, int totalCount, int visibleCapacity) {
        if (visibleCapacity <= 0)
            return;

        var scroll = _scrollOffset.Value;

        if (index < scroll)
            scroll = index;
        else if (index >= scroll + visibleCapacity)
            scroll = index - visibleCapacity + 1;

        scroll = Math.Clamp(scroll, 0, Math.Max(0, totalCount - visibleCapacity));

        if (scroll != _scrollOffset.Value) {
            _scrollOffset.Value = scroll;
            OnScrollChanged?.Invoke(scroll);
        }
    }

    private void ActivateNode(TreeViewItem<T> item) {
        if (!item.IsEnabled)
            return;

        if (item.IsBranch) {
            SetExpanded(item, !ResolveExpanded(item));
            OnSelectionChanged?.Invoke(item);
        }
        else {
            SelectItem(item);
            OnItemActivated?.Invoke(item);
        }
    }

    private void SelectItem(TreeViewItem<T> item) {
        _selectedValue.Value = item.Value;
        OnSelectionChanged?.Invoke(item);
    }

    private bool ResolveExpanded(TreeViewItem<T> item) => IsItemExpanded?.Invoke(item) ?? item.IsExpanded;

    private bool ResolveSelected(TreeViewItem<T> item) => IsItemSelected?.Invoke(item) ?? EqualityComparer<T>.Default.Equals(_selectedValue.Value, item.Value);

    private void SetExpanded(TreeViewItem<T> item, bool expanded) {
        item.IsExpanded = expanded;
        OnBranchToggled?.Invoke(item, expanded);
    }

    private void RebuildFlatList() {
        _flatNodes.Clear();
        var roots = Roots.AsT;

        if (roots == null || roots.Count == 0)
            return;

        for (var i = 0; i < roots.Count; i++) {
            var isLast = i == roots.Count - 1;
            FlattenRecursive(roots[i], 0, -1, isLast, 0UL);
        }
    }

    private void FlattenRecursive(
        TreeViewItem<T> item,
        int             depth,
        int             parentIndex,
        bool            isLastSibling,
        ulong           ancestorLastMask
    ) {
        var currentIndex = _flatNodes.Count;
        _flatNodes.Add(new FlatNode(item, depth, parentIndex, isLastSibling, ancestorLastMask));

        if (!item.IsBranch || !ResolveExpanded(item) || item.Children.Count == 0)
            return;

        var childMask = depth > 0 && isLastSibling && depth < 64
            ? ancestorLastMask | (1UL << (depth - 1))
            : ancestorLastMask;

        var childCount = item.Children.Count;

        for (var i = 0; i < childCount; i++)
            FlattenRecursive(item.Children[i], depth + 1, currentIndex, i == childCount - 1, childMask);
    }

    /// <inheritdoc />
    public Size2D Measure(LayoutContext context) {
        RebuildFlatList();
        var style = Style.AsT ?? TreeViewStyle.Default;

        var margin  = style.Margin.Resolve(context, true);
        var padding = style.Padding.Resolve(context, true);
        var border  = style.BorderStyle;

        var borderH = border != null ? 2 : 0;
        var borderW = border != null ? 2 : 0;

        var caretW = Math.Max(
            Math.Max(style.ExpandedIcon.Length, style.CollapsedIcon.Length),
            style.LeafIcon.Length
        );

        var maxWidth = 0;

        for (var i = 0; i < _flatNodes.Count; i++) {
            var node     = _flatNodes[i];
            var guideW   = node.Depth * (style.ShowTreeLines ? 2 : style.IndentSize);
            var iconW    = node.Item.IsBranch ? style.BranchIcon.Length : style.ItemIcon.Length;
            var badgeW   = node.Item.Badge is { Length: > 0 } b ? b.Length + 1 : 0;
            var rowWidth = guideW + caretW + iconW + node.Item.Label.Length + badgeW;

            if (rowWidth > maxWidth)
                maxWidth = rowWidth;
        }

        var desired = new Size2D(
            Math.Max(1, maxWidth         + margin.Horizontal + padding.Horizontal + borderW),
            Math.Max(1, _flatNodes.Count + margin.Vertical   + padding.Vertical   + borderH)
        );

        var sizing = Sizing.AsT;

        return sizing != default ? sizing.ToSize(context, desired, true) : desired;
    }

    /// <inheritdoc />
    public void Render(RenderContext context, Size2D parent) {
        var style     = Style.AsT ?? TreeViewStyle.Default;
        var origin    = context.Origin;
        var isFocused = _isFocused.Value;
        var isEnabled = IsEnabled.AsT;

        var layoutCtx = new LayoutContext(parent, context.Size);
        var margin    = style.Margin.Resolve(layoutCtx, false);

        var boxOrigin = origin + margin.Offset;

        var boxSize = new Size2D(
            Math.Max(0, parent.X - margin.Horizontal),
            Math.Max(0, parent.Y - margin.Vertical)
        );

        if (boxSize.X <= 0 || boxSize.Y <= 0)
            return;

        var innerOrigin = boxOrigin;
        var innerSize   = boxSize;

        if (style.BorderStyle != null) {
            var bStyle = isFocused
                ? style.BorderFocusedStyle ?? style.BorderNormalStyle
                : style.BorderNormalStyle;

            if (bStyle.HasValue) {
                using var _ = context.PushStyle(bStyle.Value);
                style.BorderStyle.Draw(new Rect2D(boxOrigin, boxSize), context.Canvas, context.ZIndex);
            }
            else {
                style.BorderStyle.Draw(new Rect2D(boxOrigin, boxSize), context.Canvas, context.ZIndex);
            }

            var contentBox = style.BorderStyle.GetContentBox(boxSize);
            innerOrigin = boxOrigin + contentBox.Lower;
            innerSize   = contentBox.Size;
        }

        var padding = style.Padding.Resolve(new LayoutContext(innerSize, context.Size), false);
        innerOrigin += padding.Offset;

        innerSize = new Size2D(
            Math.Max(0, innerSize.X - padding.Horizontal),
            Math.Max(0, innerSize.Y - padding.Vertical)
        );

        if (innerSize.X <= 0 || innerSize.Y <= 0)
            return;

        RebuildFlatList();
        var count = _flatNodes.Count;

        if (count == 0)
            return;

        var visibleCapacity = Math.Max(1, innerSize.Y);
        _lastVisibleRows = visibleCapacity;

        var active = Math.Clamp(_activeIndex.Value, 0, count - 1);
        _activeIndex.Value = active;

        if (_needsEnsureVisible) {
            EnsureVisible(active, count, visibleCapacity);
            _needsEnsureVisible = false;
        }

        var scrollOffset = Math.Clamp(_scrollOffset.Value, 0, Math.Max(0, count - visibleCapacity));
        _scrollOffset.Value = scrollOffset;

        var needsScrollBar = style.ShowScrollBar && count > visibleCapacity && innerSize.X > 1;
        var contentWidth   = needsScrollBar ? innerSize.X - 1 : innerSize.X;
        var maxRight       = innerOrigin.X + contentWidth;

        using var clipScope = context.PushClip(new Rect2D(innerOrigin - origin, new Size2D(contentWidth, innerSize.Y)));

        while (_rowHitTargets.Count < visibleCapacity)
            _rowHitTargets.Add(new object());

        var caretLen = Math.Max(
            Math.Max(style.ExpandedIcon.Length, style.CollapsedIcon.Length),
            style.LeafIcon.Length
        );

        for (var row = 0; row < visibleCapacity; row++) {
            var itemIndex = scrollOffset + row;

            if (itemIndex >= count)
                break;

            var flat       = _flatNodes[itemIndex];
            var item       = flat.Item;
            var isSelected = ResolveSelected(item);
            var isCursor   = isFocused && itemIndex == active;
            var isHovered  = _hoveredRow == itemIndex;
            var rowEnabled = isEnabled && item.IsEnabled;

            var y       = innerOrigin.Y + row;
            var localY  = y             - origin.Y;
            var localX0 = innerOrigin.X - origin.X;

            var rowStyle = !rowEnabled
                ? style.DisabledStyle
                : isCursor || isSelected
                    ? isCursor || isFocused
                        ? style.FocusedRowStyle ?? style.SelectedStyle
                        : style.SelectedStyle
                    : isHovered
                        ? style.HoverStyle
                        : style.NormalStyle;

            // Fill full row background if rowStyle defines a background
            if (rowStyle is { BColor: { IsDefault: false, IsInherit: false } }) {
                var fillChar = new AnsiChar(' ', new NKStyle(rowStyle.Value.FColor, rowStyle.Value.BColor, rowStyle.Value.Styles));
                context.Canvas.DrawHorizontalLine(fillChar, innerOrigin.X, y, contentWidth, context.ZIndex);
            }

            var currentX = innerOrigin.X;

            // 1. Tree guides / indentation
            if (flat.Depth > 0 && currentX < maxRight) {
                var guideStyle = rowStyle is { BColor: { IsDefault: false, IsInherit: false } }
                    ? (style.GuideStyle ?? NKStyle.Default).WithBColor(rowStyle.Value.BColor)
                    : style.GuideStyle ?? rowStyle ?? NKStyle.Default;

                if (style.ShowTreeLines) {
                    for (var d = 0; d < flat.Depth - 1 && currentX < maxRight; d++) {
                        var hasPipe = (flat.AncestorLastMask & (1UL << d)) == 0;
                        DrawClippedText(context, new AnsiString(hasPipe ? "│ " : "  ", guideStyle), currentX, y, maxRight, context.ZIndex);
                        currentX += 2;
                    }

                    if (currentX < maxRight) {
                        DrawClippedText(context, new AnsiString(flat.IsLastSibling ? "└─" : "├─", guideStyle), currentX, y, maxRight, context.ZIndex);
                        currentX += 2;
                    }
                }
                else {
                    var indent = flat.Depth * Math.Max(1, style.IndentSize);
                    currentX += indent;
                }
            }

            // 2. Expand/Collapse caret
            if (caretLen > 0 && currentX < maxRight) {
                var caretStr = item.IsBranch
                    ? ResolveExpanded(item) ? style.ExpandedIcon : style.CollapsedIcon
                    : style.LeafIcon;

                var caretStyle = rowStyle ?? style.ExpandIconStyle ?? NKStyle.Default;

                if (!rowStyle.HasValue && item.IsBranch && style.ExpandIconStyle.HasValue)
                    caretStyle = style.ExpandIconStyle.Value;

                DrawClippedText(context, new AnsiString(caretStr.PadRight(caretLen), caretStyle), currentX, y, maxRight, context.ZIndex);
                currentX += caretLen;
            }

            // 3. Optional Node Icon
            var typeIcon = item.IsBranch ? style.BranchIcon : style.ItemIcon;

            if (!string.IsNullOrEmpty(typeIcon) && currentX < maxRight) {
                DrawClippedText(context, new AnsiString(typeIcon, rowStyle ?? NKStyle.Default), currentX, y, maxRight, context.ZIndex);
                currentX += typeIcon.Length;
            }

            // 4. Label
            if (item.Label.Length > 0 && currentX < maxRight) {
                DrawClippedText(context, item.Label, currentX, y, maxRight, context.ZIndex, rowStyle);
                currentX += item.Label.Length;
            }

            // 5. Optional Badge
            if (item.Badge is { Length: > 0 } badge && currentX + 1 < maxRight) {
                var badgeStyle = rowStyle ?? style.BadgeStyle ?? NKStyle.Default;
                context.Canvas.Draw(new AnsiString(" "), currentX, y, context.ZIndex, rowStyle);
                DrawClippedText(context, badge, currentX + 1, y, maxRight, context.ZIndex, rowStyle ?? badgeStyle);
            }

            // Register row hit target (click & hover)
            var capturedIndex = itemIndex;
            var capturedItem  = item;

            context.RegisterHitTarget(
                _rowHitTargets[row],
                new Rect2D(new Point2D(localX0, localY), new Size2D(contentWidth, 1)),
                HitTestBehavior.OPAQUE,
                _ => {
                    if (!IsEnabled.AsT || !capturedItem.IsEnabled)
                        return;

                    Focus();
                    _activeIndex.Value = capturedIndex;

                    if (capturedItem.IsBranch && ToggleBranchOnClick.AsT) {
                        SetExpanded(capturedItem, !ResolveExpanded(capturedItem));
                        OnSelectionChanged?.Invoke(capturedItem);
                    }
                    else {
                        SelectItem(capturedItem);
                        OnItemActivated?.Invoke(capturedItem);
                    }
                },
                _ => _hoveredRow = capturedIndex,
                _ => {
                    if (_hoveredRow == capturedIndex)
                        _hoveredRow = -1;
                }
            );
        }

        // Translucent overlay target on `this` so mouse wheel scrolls cleanly over rows and empty space
        var wheelStep = Math.Max(1, WheelDelta.AsT);
        var maxScroll = Math.Max(0, count - visibleCapacity);

        context.RegisterHitTarget(
            this,
            new Rect2D(innerOrigin - origin, innerSize),
            HitTestBehavior.TRANSLUCENT,
            onScroll: args => {
                if (args.IsWheelUp && _scrollOffset.Value > 0) {
                    _scrollOffset.Value = Math.Max(0, _scrollOffset.Value - wheelStep);
                    OnScrollChanged?.Invoke(_scrollOffset.Value);
                    args.Handled = true;
                }
                else if (args.IsWheelDown && _scrollOffset.Value < maxScroll) {
                    _scrollOffset.Value = Math.Min(maxScroll, _scrollOffset.Value + wheelStep);
                    OnScrollChanged?.Invoke(_scrollOffset.Value);
                    args.Handled = true;
                }
            }
        );

        // Vertical scrollbar (or compact overflow indicators when scrollbar is hidden)
        if (needsScrollBar) {
            var barX       = innerOrigin.X + innerSize.X - 1;
            var barY       = innerOrigin.Y;
            var trackStyle = style.ScrollBarTrackStyle ?? NKStyle.Default;
            var thumbStyle = style.ScrollBarThumbStyle ?? NKStyle.Default;

            context.Canvas.DrawVerticalLine(new AnsiChar(style.ScrollBarTrackChar, trackStyle), barX, barY, visibleCapacity, context.ZIndex);

            var thumbHeight = Math.Clamp(
                (int)Math.Round((float)visibleCapacity * visibleCapacity / Math.Max(count, 1)),
                1,
                visibleCapacity
            );

            var maxThumbOffset = visibleCapacity - thumbHeight;

            var thumbOffset = maxScroll > 0
                ? (int)Math.Round((float)scrollOffset / maxScroll * maxThumbOffset)
                : 0;

            thumbOffset = Math.Clamp(thumbOffset, 0, maxThumbOffset);

            context.Canvas.DrawVerticalLine(new AnsiChar(style.ScrollBarThumbChar, thumbStyle), barX, barY + thumbOffset, thumbHeight, context.ZIndex + 1);
        }
        else {
            if (scrollOffset > 0) {
                var indStyle = style.ScrollIndicatorStyle ?? NKStyle.Default;
                context.Canvas.Draw(new AnsiChar('▲', indStyle), innerOrigin.X + innerSize.X - 1, innerOrigin.Y, context.ZIndex + 1);
            }

            if (scrollOffset + visibleCapacity < count) {
                var indStyle = style.ScrollIndicatorStyle ?? NKStyle.Default;
                context.Canvas.Draw(new AnsiChar('▼', indStyle), innerOrigin.X + innerSize.X - 1, innerOrigin.Y + innerSize.Y - 1, context.ZIndex + 1);
            }
        }
    }

    private static void DrawClippedText(
        RenderContext context,
        AnsiString    str,
        int           x,
        int           y,
        int           maxRight,
        int           z,
        NKStyle?      ambientStyle = null
    ) {
        var remaining = maxRight - x;

        if (remaining <= 0 || str.Length == 0)
            return;

        var slice = str.Length > remaining ? str.Substring(0, remaining) : str;
        context.Canvas.Draw(slice, x, y, z, ambientStyle);
    }
}