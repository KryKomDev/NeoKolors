// NeoKolors
// Copyright (c) 2026 KryKom

using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     A declarative interactive list selection element supporting both single-selection
///     (e.g. radio buttons, option pickers) and multiple-selection (e.g. checkbox lists,
///     tags),
///     keyboard arrow navigation, mouse hovering, clicking, viewport scrolling, and reactive
///     state.
/// </summary>
/// <typeparam name="T">The type of the item values.</typeparam>
public class SelectionList<T> : IFocusableElement {

    private readonly Signal<T?>               _selectedItem;
    private readonly Signal<int>              _selectedIndex;
    private readonly Signal<IReadOnlyList<T>> _selectedItems;
    private readonly HashSet<int>             _selectedIndices = [];
    private readonly Signal<int>              _activeIndex;
    private readonly Signal<bool>             _isFocused;
    private readonly object                   _scrollHitTarget = new();

    private int _scrollOffset = 0;

    /// <summary>
    ///     Gets the collection of selectable items displayed by this control.
    /// </summary>
    public IReadOnlyList<SelectionItem<T>> Items { get; init; }

    /// <summary>
    ///     Gets the selection behavior mode (<see cref="SelectionMode.SINGLE" /> or
    ///     <see cref="SelectionMode.MULTIPLE" />).
    /// </summary>
    public SelectionMode Mode { get; init; } = SelectionMode.SINGLE;

    /// <summary>
    ///     Gets the layout orientation (<see cref="SelectionOrientation.VERTICAL" /> or
    ///     <see cref="SelectionOrientation.HORIZONTAL" />).
    /// </summary>
    public SelectionOrientation Orientation { get; init; } = SelectionOrientation.VERTICAL;

    /// <summary>
    ///     Gets or sets the visual style configuration for the selection list.
    /// </summary>
    public Bindable<SelectionListStyle> Style { get; init; } = SelectionListStyle.Default;

    /// <summary>
    ///     Gets the reactive selected item (used in <see cref="SelectionMode.SINGLE" />).
    /// </summary>
    public Bindable<T?> SelectedItem {
        get => _selectedItem;
        init => _selectedItem = value.Value as Signal<T?> ?? new Signal<T?>(value.AsT);
    }

    /// <summary>
    ///     Gets the reactive 0-based index of the selected item in
    ///     <see cref="SelectionMode.SINGLE" /> (-1 if none).
    /// </summary>
    public Bindable<int> SelectedIndex {
        get => _selectedIndex;
        init => _selectedIndex = value.Value as Signal<int> ?? new Signal<int>(value.AsT);
    }

    /// <summary>
    ///     Gets the reactive list of selected items (used in <see cref="SelectionMode.MULTIPLE" />
    ///     ).
    /// </summary>
    public Bindable<IReadOnlyList<T>> SelectedItems {
        get => _selectedItems;
        init => _selectedItems = value.Value as Signal<IReadOnlyList<T>> ?? new Signal<IReadOnlyList<T>>(value.AsT ?? []);
    }

    /// <summary>
    ///     Gets the reactive 0-based index of the currently active item (keyboard cursor focus).
    /// </summary>
    public Bindable<int> ActiveIndex {
        get => _activeIndex;
        init => _activeIndex = value.Value as Signal<int> ?? new Signal<int>(Math.Max(0, value.AsT));
    }

    /// <summary>
    ///     Gets the reactive focus state of the selection list.
    /// </summary>
    public Bindable<bool> IsFocused {
        get => _isFocused;
        init => _isFocused = value.Value as Signal<bool> ?? new Signal<bool>(value.AsT);
    }

    /// <inheritdoc />
    public bool HasFocus => _isFocused.Value;

    /// <summary>
    ///     Gets or sets whether clicking an item or the control automatically gives it keyboard
    ///     focus. Default is <c>true</c>.
    /// </summary>
    public Bindable<bool> AutoFocusOnClick { get; init; } = true;

    /// <summary>
    ///     Gets or sets whether clicking outside the active selection list automatically removes
    ///     focus. Default is <c>false</c>.
    /// </summary>
    public Bindable<bool> BlurOnClickOutside { get; init; } = false;

    /// <summary>
    ///     Gets or sets whether keyboard navigation wraps around when reaching the beginning or
    ///     end of the list. Default is <c>true</c>.
    /// </summary>
    public Bindable<bool> WrapNavigation { get; init; } = true;

    /// <summary>
    ///     Gets or sets whether an already selected item can be deselected in
    ///     <see cref="SelectionMode.SINGLE" />.
    ///     Default is <c>false</c> for single mode, <c>true</c> for multiple mode.
    /// </summary>
    public Bindable<bool> AllowEmptySelection { get; init; }

    /// <summary>
    ///     Gets or sets whether the entire selection control accepts interaction. Default is
    ///     <c>true</c>.
    /// </summary>
    public Bindable<bool> IsEnabled { get; init; } = true;

    /// <summary>
    ///     Gets the current viewport scroll offset (index of the first visible item).
    /// </summary>
    public int ScrollOffset => _scrollOffset;

    /// <summary>Callback invoked when the single selection changes.</summary>
    public Action<T?>? OnSelectionChanged { get; init; }

    /// <summary>Callback invoked when the multiple selection collection changes.</summary>
    public Action<IReadOnlyList<T>>? OnMultipleSelectionChanged { get; init; }

    /// <summary>
    ///     Callback invoked when an item is toggled, providing the item value and its new
    ///     selection state.
    /// </summary>
    public Action<T, bool>? OnItemToggled { get; init; }

    /// <summary>Callback invoked when Enter is pressed on an active item.</summary>
    public Action<T>? OnSubmit { get; init; }

    /// <summary>Callback invoked when keyboard focus changes.</summary>
    public Action<bool>? OnFocusChanged { get; init; }

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectionList{T}" /> class.
    /// </summary>
    public SelectionList(
        IEnumerable<SelectionItem<T>> items,
        SelectionMode                 mode                       = SelectionMode.SINGLE,
        SelectionOrientation          orientation                = SelectionOrientation.VERTICAL,
        SelectionListStyle?           style                      = null,
        Bindable<T?>?                 selectedItem               = null,
        Bindable<int>?                selectedIndex              = null,
        Bindable<IReadOnlyList<T>>?   selectedItems              = null,
        Action<T?>?                   onSelectionChanged         = null,
        Action<IReadOnlyList<T>>?     onMultipleSelectionChanged = null,
        Action<T, bool>?              onItemToggled              = null,
        Action<T>?                    onSubmit                   = null,
        Action<bool>?                 onFocusChanged             = null,
        Bindable<bool>?               isFocused                  = null,
        Bindable<bool>?               autoFocusOnClick           = null,
        Bindable<bool>?               blurOnClickOutside         = null,
        Bindable<bool>?               wrapNavigation             = null,
        Bindable<bool>?               allowEmptySelection        = null
    ) {
        var itemList = items as IReadOnlyList<SelectionItem<T>> ?? [.. items];
        Items       = itemList;
        Mode        = mode;
        Orientation = orientation;

        if (style != null)
            Style = style;
        else if (mode == SelectionMode.MULTIPLE)
            Style = SelectionListStyle.Checkbox;

        _isFocused = isFocused?.Value as Signal<bool> ?? new Signal<bool>(isFocused?.AsT ?? false);

        if (autoFocusOnClick.HasValue)
            AutoFocusOnClick = autoFocusOnClick.Value;

        if (blurOnClickOutside.HasValue)
            BlurOnClickOutside = blurOnClickOutside.Value;

        if (wrapNavigation.HasValue)
            WrapNavigation = wrapNavigation.Value;

        AllowEmptySelection = allowEmptySelection ?? mode == SelectionMode.MULTIPLE;

        OnSelectionChanged         = onSelectionChanged;
        OnMultipleSelectionChanged = onMultipleSelectionChanged;
        OnItemToggled              = onItemToggled;
        OnSubmit                   = onSubmit;
        OnFocusChanged             = onFocusChanged;

        // Initialize single selection state
        var initialIdx = selectedIndex?.AsT ?? -1;
        T?  initialVal = default;

        if (selectedItem is { AsT: not null }) {
            initialVal = selectedItem.Value.AsT;

            for (var i = 0; i < itemList.Count; i++)
                if (EqualityComparer<T>.Default.Equals(itemList[i].Value, initialVal)) {
                    initialIdx = i;

                    break;
                }
        }
        else if (initialIdx >= 0 && initialIdx < itemList.Count) {
            initialVal = itemList[initialIdx].Value;
        }

        _selectedIndex = selectedIndex?.Value as Signal<int> ?? new Signal<int>(initialIdx);
        _selectedItem  = selectedItem?.Value as Signal<T?>   ?? new Signal<T?>(initialVal);

        // Initialize multiple selection state
        var initialList = selectedItems?.AsT ?? [];

        _selectedItems = selectedItems?.Value as Signal<IReadOnlyList<T>> ??
            new Signal<IReadOnlyList<T>>(initialList);

        if (initialList.Count > 0)
            for (var i = 0; i < itemList.Count; i++)
                if (initialList.Contains(itemList[i].Value))
                    _selectedIndices.Add(i);

        var activeStart = initialIdx >= 0 ? initialIdx : 0;
        _activeIndex = new Signal<int>(activeStart);
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectionList{T}" /> class from raw items
    ///     and a label selector.
    /// </summary>
    public SelectionList(
        IEnumerable<T>       items,
        Func<T, AnsiString>? labelSelector = null,
        SelectionMode        mode          = SelectionMode.SINGLE,
        SelectionOrientation orientation   = SelectionOrientation.VERTICAL,
        SelectionListStyle?  style         = null
    ) : this(
        items.Select(x => new SelectionItem<T>(x, labelSelector != null ? labelSelector(x) : new AnsiString(x?.ToString() ?? string.Empty))),
        mode,
        orientation,
        style
    ) { }

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectionList{T}" /> class with variable
    ///     item parameters.
    /// </summary>
    public SelectionList(params SelectionItem<T>[] items) : this((IEnumerable<SelectionItem<T>>)items) { }

    /// <inheritdoc />
    public void Focus() {
        if (_isFocused.Value)
            return;

        _isFocused.Value = true;
        OnFocusChanged?.Invoke(true);
    }

    /// <inheritdoc />
    public void Blur() {
        if (!_isFocused.Value)
            return;

        _isFocused.Value = false;
        OnFocusChanged?.Invoke(false);
    }

    /// <summary>
    ///     Checks whether the item at the specified 0-based index is currently selected.
    /// </summary>
    public bool IsSelectedAt(int index) {
        if (index < 0 || index >= Items.Count)
            return false;

        return Mode                == SelectionMode.SINGLE
            ? _selectedIndex.Value == index
            : _selectedIndices.Contains(index);
    }

    /// <summary>
    ///     Checks whether the specified item value is currently selected.
    /// </summary>
    public bool IsSelected(T item) {
        for (var i = 0; i < Items.Count; i++)
            if (EqualityComparer<T>.Default.Equals(Items[i].Value, item))
                return IsSelectedAt(i);

        return false;
    }

    /// <summary>
    ///     Selects or toggles the item at the specified 0-based index.
    /// </summary>
    public void ToggleOrSelectAt(int index) {
        if (index < 0 || index >= Items.Count)
            return;

        var item = Items[index];

        if (!item.IsEnabled)
            return;

        if (Mode == SelectionMode.SINGLE) {
            if (_selectedIndex.Value == index) {
                if (AllowEmptySelection.AsT) {
                    _selectedIndex.Value = -1;
                    _selectedItem.Value  = default;
                    OnSelectionChanged?.Invoke(default);
                    OnItemToggled?.Invoke(item.Value, false);
                }
            }
            else {
                _selectedIndex.Value = index;
                _selectedItem.Value  = item.Value;
                OnSelectionChanged?.Invoke(item.Value);
                OnItemToggled?.Invoke(item.Value, true);
            }
        }
        else {
            var isNowSelected = !_selectedIndices.Contains(index);

            if (isNowSelected)
                _selectedIndices.Add(index);
            else
                _selectedIndices.Remove(index);

            UpdateMultipleSelectionList();
            OnItemToggled?.Invoke(item.Value, isNowSelected);
            OnMultipleSelectionChanged?.Invoke(_selectedItems.Value);
        }
    }

    /// <summary>
    ///     Selects all enabled items in <see cref="SelectionMode.MULTIPLE" />.
    /// </summary>
    public void SelectAll() {
        if (Mode != SelectionMode.MULTIPLE)
            return;

        for (var i = 0; i < Items.Count; i++)
            if (Items[i].IsEnabled)
                _selectedIndices.Add(i);

        UpdateMultipleSelectionList();
        OnMultipleSelectionChanged?.Invoke(_selectedItems.Value);
    }

    /// <summary>
    ///     Deselects all items in <see cref="SelectionMode.MULTIPLE" />.
    /// </summary>
    public void DeselectAll() {
        if (Mode != SelectionMode.MULTIPLE)
            return;

        _selectedIndices.Clear();
        UpdateMultipleSelectionList();
        OnMultipleSelectionChanged?.Invoke(_selectedItems.Value);
    }

    /// <summary>
    ///     Synchronizes the selected item in <see cref="SelectionMode.SINGLE" /> without firing
    ///     change callbacks.
    /// </summary>
    public void SetSelectedItem(T? value) {
        if (Mode != SelectionMode.SINGLE)
            return;

        var idx = -1;

        for (var i = 0; i < Items.Count; i++)
            if (EqualityComparer<T>.Default.Equals(Items[i].Value, value)) {
                idx = i;

                break;
            }

        _selectedIndex.Value = idx;
        _selectedItem.Value  = idx >= 0 ? Items[idx].Value : default;

        if (idx >= 0)
            _activeIndex.Value = idx;
    }

    /// <summary>
    ///     Synchronizes the selected items in <see cref="SelectionMode.MULTIPLE" /> without firing
    ///     change callbacks.
    /// </summary>
    public void SetSelectedItems(IEnumerable<T> values) {
        if (Mode != SelectionMode.MULTIPLE)
            return;

        var valueSet = values as HashSet<T> ?? new HashSet<T>(values);
        _selectedIndices.Clear();

        for (var i = 0; i < Items.Count; i++)
            if (valueSet.Contains(Items[i].Value))
                _selectedIndices.Add(i);

        UpdateMultipleSelectionList();
    }

    private void UpdateMultipleSelectionList() {
        var list = new List<T>(_selectedIndices.Count);

        for (var i = 0; i < Items.Count; i++)
            if (_selectedIndices.Contains(i))
                list.Add(Items[i].Value);

        _selectedItems.Value = list;
    }

    /// <summary>
    ///     Moves the keyboard cursor to the next interactive item.
    /// </summary>
    public void MoveActiveNext() {
        if (Items.Count == 0)
            return;

        var start = _activeIndex.Value;
        var count = Items.Count;

        for (var step = 1; step <= count; step++) {
            var candidate = (start + step) % count;

            if (!WrapNavigation.AsT && start + step >= count)
                break;

            if (Items[candidate].IsEnabled) {
                _activeIndex.Value = candidate;

                break;
            }
        }
    }

    /// <summary>
    ///     Moves the keyboard cursor to the previous interactive item.
    /// </summary>
    public void MoveActivePrevious() {
        if (Items.Count == 0)
            return;

        var start = _activeIndex.Value;
        var count = Items.Count;

        for (var step = 1; step <= count; step++) {
            var candidate = (start - step + count) % count;

            if (!WrapNavigation.AsT && start - step < 0)
                break;

            if (Items[candidate].IsEnabled) {
                _activeIndex.Value = candidate;

                break;
            }
        }
    }

    /// <summary>
    ///     Moves the keyboard cursor to the first interactive item.
    /// </summary>
    public void MoveActiveFirst() {
        for (var i = 0; i < Items.Count; i++)
            if (Items[i].IsEnabled) {
                _activeIndex.Value = i;

                break;
            }
    }

    /// <summary>
    ///     Moves the keyboard cursor to the last interactive item.
    /// </summary>
    public void MoveActiveLast() {
        for (var i = Items.Count - 1; i >= 0; i--)
            if (Items[i].IsEnabled) {
                _activeIndex.Value = i;

                break;
            }
    }

    /// <inheritdoc />
    public bool HandleKey(KeyEventArgs args) {
        if (!IsEnabled.AsT || Items.Count == 0 || args.Up)
            return false;

        if (Orientation == SelectionOrientation.VERTICAL) {
            if (args.Key == KeyCode.ARROW_UP) {
                MoveActivePrevious();

                return true;
            }

            if (args.Key == KeyCode.ARROW_DOWN) {
                MoveActiveNext();

                return true;
            }

            if (args.Key == KeyCode.PAGE_UP) {
                for (var i = 0; i < 5; i++)
                    MoveActivePrevious();

                return true;
            }

            if (args.Key == KeyCode.PAGE_DOWN) {
                for (var i = 0; i < 5; i++)
                    MoveActiveNext();

                return true;
            }
        }
        else {
            if (args.Key == KeyCode.ARROW_LEFT) {
                MoveActivePrevious();

                return true;
            }

            if (args.Key == KeyCode.ARROW_RIGHT) {
                MoveActiveNext();

                return true;
            }
        }

        if (args.Key == KeyCode.HOME) {
            MoveActiveFirst();

            return true;
        }

        if (args.Key == KeyCode.END) {
            MoveActiveLast();

            return true;
        }

        if (args.Key == KeyCode.SPACE) {
            var cur = _activeIndex.Value;

            if (cur >= 0 && cur < Items.Count && Items[cur].IsEnabled) {
                ToggleOrSelectAt(cur);

                return true;
            }
        }

        if (args.Key == KeyCode.ENTER) {
            var cur = _activeIndex.Value;

            if (cur >= 0 && cur < Items.Count && Items[cur].IsEnabled) {
                ToggleOrSelectAt(cur);
                OnSubmit?.Invoke(Items[cur].Value);

                return true;
            }
        }

        var isCtrl = (args.Modifiers & (KeyModifiers.LEFT_CTRL | KeyModifiers.RIGHT_CTRL)) != 0;

        if (Mode == SelectionMode.MULTIPLE && isCtrl) {
            if (args.Key == KeyCode.A || args.Char is 'a' or 'A') {
                SelectAll();

                return true;
            }

            if (args.Key == KeyCode.D || args.Char is 'd' or 'D') {
                DeselectAll();

                return true;
            }
        }

        return false;
    }

    /// <inheritdoc />
    public Size2D Measure(LayoutContext context) {
        var style          = Style.AsT;
        var padding        = style.Padding.Resolve(context, true);
        var margin         = style.Margin.Resolve(context, true);
        var borderOverhead = style.BorderStyle?.GetBorderBox(Size2D.Zero) ?? Size2D.Zero;

        var overheadX = padding.Horizontal + margin.Horizontal + borderOverhead.X;
        var overheadY = padding.Vertical   + margin.Vertical   + borderOverhead.Y;

        var cursorLen = style.CursorIndicator?.Length     ?? 0;
        var selLen    = style.SelectedIndicator?.Length   ?? 0;
        var unselLen  = style.UnselectedIndicator?.Length ?? 0;
        var prefixLen = cursorLen + Math.Max(selLen, unselLen);

        var count   = Items.Count;
        var itemGap = style.ItemGap;

        if (Orientation == SelectionOrientation.VERTICAL) {
            var maxItemW = 0;
            var totalH   = 0;

            for (var i = 0; i < count; i++) {
                var item = Items[i];
                int contentW;
                var contentH = 1;

                if (item.Content != null) {
                    var measured = item.Content.Measure(context);
                    contentW = measured.X;
                    contentH = Math.Max(1, measured.Y);
                }
                else {
                    contentW = item.Label.Length;

                    if (!string.IsNullOrEmpty(item.Description))
                        contentW += 3 + item.Description.Length; // " - " + desc
                }

                var itemW = prefixLen + contentW;

                if (itemW > maxItemW)
                    maxItemW = itemW;

                totalH += contentH;
            }

            if (count > 1)
                totalH += (count - 1) * itemGap;

            return new Size2D(maxItemW + overheadX, totalH + overheadY);
        }
        else {
            var totalW   = 0;
            var maxItemH = 1;

            for (var i = 0; i < count; i++) {
                var item = Items[i];
                int contentW;
                var contentH = 1;

                if (item.Content != null) {
                    var measured = item.Content.Measure(context);
                    contentW = measured.X;
                    contentH = Math.Max(1, measured.Y);
                }
                else {
                    contentW = item.Label.Length;

                    if (!string.IsNullOrEmpty(item.Description))
                        contentW += 3 + item.Description.Length;
                }

                totalW += prefixLen + contentW;

                if (contentH > maxItemH)
                    maxItemH = contentH;
            }

            if (count > 1)
                totalW += (count - 1) * Math.Max(2, itemGap);

            return new Size2D(totalW + overheadX, maxItemH + overheadY);
        }
    }

    /// <inheritdoc />
    public void Render(RenderContext context, Size2D parent) {
        var count = Items.Count;

        if (count == 0)
            return;

        var style         = Style.AsT;
        var layoutContext = new LayoutContext(parent, context.Size);
        var padding       = style.Padding.Resolve(layoutContext);
        var margin        = style.Margin.Resolve(layoutContext);

        var isFocused = _isFocused.Value;
        var origin    = context.Origin;

        var borderOrigin = new Point2D(margin.Left, margin.Top);

        var borderSize = new Size2D(
            Math.Max(0, parent.X - margin.Horizontal),
            Math.Max(0, parent.Y - margin.Vertical)
        );

        if (borderSize.X <= 0 || borderSize.Y <= 0)
            return;

        // Draw Border if present
        if (style.BorderStyle != null && borderSize is { X: > 0, Y: > 0 }) {
            var       bStyle = isFocused ? style.BorderFocusedStyle ?? style.BorderNormalStyle : style.BorderNormalStyle;
            using var _      = context.PushStyle(bStyle ?? default);
            style.BorderStyle.Draw(new Rect2D(origin + borderOrigin, borderSize), context.Canvas, context.ZIndex);
        }

        var contentBox  = style.BorderStyle?.GetContentBox(borderSize) ?? new Rect2D(Point2D.Zero, borderSize);
        var innerOrigin = origin + borderOrigin + contentBox.Lower + padding.Offset;

        var innerSize = new Size2D(
            Math.Max(0, contentBox.SizeX - padding.Horizontal),
            Math.Max(0, contentBox.SizeY - padding.Vertical)
        );

        if (innerSize.X <= 0 || innerSize.Y <= 0)
            return;

        // Outside click dismissal to blur when active
        if (isFocused && BlurOnClickOutside.AsT)
            using (context.PushGlobal())
            using (context.PushZIndex(Math.Max(0, context.ZIndex - 1))) {
                context.RegisterHitTarget(
                    "SelectionList_Backdrop",
                    new Rect2D(0, 0, context.CanvasWidth, context.CanvasHeight),
                    HitTestBehavior.TRANSLUCENT,
                    onMouseDown: _ => Blur(),
                    onClick: _ => Blur()
                );
            }

        var cursorInd = style.CursorIndicator;
        var selInd    = style.SelectedIndicator;
        var unselInd  = style.UnselectedIndicator;
        var cursorLen = cursorInd?.Length ?? 0;
        var indLen    = Math.Max(selInd?.Length ?? 0, unselInd?.Length ?? 0);
        var isEnabled = IsEnabled.AsT;

        using var clipScope = context.PushClip(new Rect2D(innerOrigin - origin, innerSize));

        if (Orientation == SelectionOrientation.VERTICAL)
            RenderVertical(context, innerOrigin, innerSize, count, style, cursorInd, selInd, unselInd, cursorLen, indLen, isFocused, isEnabled);
        else
            RenderHorizontal(context, innerOrigin, innerSize, count, style, cursorInd, selInd, unselInd, cursorLen, indLen, isFocused, isEnabled);
    }

    private void RenderVertical(
        RenderContext      context,
        Point2D            innerOrigin,
        Size2D             innerSize,
        int                count,
        SelectionListStyle style,
        string?            cursorInd,
        string?            selInd,
        string?            unselInd,
        int                cursorLen,
        int                indLen,
        bool               isFocused,
        bool               isEnabled
    ) {
        var itemGap         = style.ItemGap;
        var stepH           = 1 + itemGap;
        var visibleCapacity = Math.Max(1, (innerSize.Y + itemGap) / stepH);

        // Adjust scroll offset to keep active index in view
        var active = _activeIndex.Value;

        if (active < _scrollOffset)
            _scrollOffset = active;
        else if (active >= _scrollOffset + visibleCapacity)
            _scrollOffset = active - visibleCapacity + 1;

        _scrollOffset = Math.Clamp(_scrollOffset, 0, Math.Max(0, count - visibleCapacity));

        // Register interactive wheel scroll over list area
        context.RegisterHitTarget(
            _scrollHitTarget,
            new Rect2D(innerOrigin - context.Origin, innerSize),
            HitTestBehavior.TRANSLUCENT,
            onScroll: args => {
                if (args.IsWheelUp && _scrollOffset > 0) {
                    _scrollOffset--;
                    args.Handled = true;
                }
                else if (args.IsWheelDown && _scrollOffset + visibleCapacity < count) {
                    _scrollOffset++;
                    args.Handled = true;
                }
            }
        );

        for (var row = 0; row < visibleCapacity; row++) {
            var itemIndex = _scrollOffset + row;

            if (itemIndex >= count)
                break;

            var item        = Items[itemIndex];
            var isSelected  = IsSelectedAt(itemIndex);
            var isActive    = isFocused && itemIndex == active;
            var isHovered   = item.IsHovered.Value;
            var itemEnabled = isEnabled && item.IsEnabled;

            var y = innerOrigin.Y + row * stepH;

            // Resolve composite styles
            var rowStyle = !itemEnabled
                ? style.ItemDisabledStyle
                : isSelected && (isActive || isHovered)
                    ? style.ItemSelectedActiveStyle ?? style.ItemSelectedStyle
                    : isActive || isHovered
                        ? isActive ? style.ItemActiveStyle : style.ItemHoverStyle
                        : isSelected
                            ? style.ItemSelectedStyle
                            : style.ItemNormalStyle;

            var currentX = innerOrigin.X;

            // 1. Draw Cursor Indicator
            if (cursorLen > 0) {
                if (isActive && cursorInd != null) {
                    var cStyle = style.CursorStyle ?? rowStyle ?? default;
                    context.Canvas.Draw(new AnsiString(cursorInd, cStyle), currentX, y, context.ZIndex);
                }
                else {
                    context.Canvas.Draw(new AnsiString(new string(' ', cursorLen), rowStyle ?? default), currentX, y, context.ZIndex);
                }

                currentX += cursorLen;
            }

            // 2. Draw Selection Indicator (Radio / Checkbox)
            if (indLen > 0) {
                var indGlyph = isSelected ? selInd : unselInd;
                var indStyle = isSelected ? style.SelectedIndicatorStyle : style.UnselectedIndicatorStyle;

                if (!string.IsNullOrEmpty(indGlyph))
                    context.Canvas.Draw(new AnsiString(indGlyph, indStyle ?? rowStyle ?? default), currentX, y, context.ZIndex);

                currentX += indLen;
            }

            // 3. Draw Item Content (or Label & Description)
            if (item.Content != null) {
                var availW      = Math.Max(0, innerOrigin.X + innerSize.X - currentX);
                var childOffset = new Point2D(currentX                    - context.Origin.X, y - context.Origin.Y);
                var childSize   = new Size2D(availW, 1);

                using (context.PushScope(childOffset, new Rect2D(Point2D.Zero, childSize), contextArea: new Rect2D(Point2D.Zero, childSize))) {
                    item.Content.Render(context, childSize);
                }
            }
            else {
                // Draw Item Label
                var labelStyle = item.CustomStyle.HasValue
                    ? rowStyle?.With(item.CustomStyle.Value) ?? item.CustomStyle.Value
                    : rowStyle                               ?? default;

                context.Canvas.Draw(DropdownButton.ComposeWithBaseStyle(item.Label, labelStyle), currentX, y, context.ZIndex);
                currentX += item.Label.Length;

                // 4. Draw Optional Description
                if (!string.IsNullOrEmpty(item.Description) && currentX + 3 < innerOrigin.X + innerSize.X) {
                    var descStyle = style.DescriptionStyle ?? rowStyle ?? default;
                    context.Canvas.Draw(new AnsiString(" - " + item.Description, descStyle), currentX, y, context.ZIndex);
                }
            }

            // Register hit target for this item row
            var itemCapture  = item;
            var indexCapture = itemIndex;

            context.RegisterHitTarget(
                itemCapture.HitTargetToken,
                new Rect2D(new Point2D(innerOrigin.X - context.Origin.X, y - context.Origin.Y), new Size2D(innerSize.X, 1)),
                HitTestBehavior.OPAQUE,
                isHovered: itemCapture.IsHovered,
                onMouseDown: _ => {
                    if (!itemCapture.IsEnabled || !isEnabled)
                        return;

                    if (!isFocused && AutoFocusOnClick.AsT)
                        Focus();

                    _activeIndex.Value = indexCapture;
                },
                onClick: _ => {
                    if (!itemCapture.IsEnabled || !isEnabled)
                        return;

                    if (!isFocused && AutoFocusOnClick.AsT)
                        Focus();

                    _activeIndex.Value = indexCapture;
                    ToggleOrSelectAt(indexCapture);
                }
            );
        }

        // Render scroll indicators if overflow
        if (_scrollOffset > 0 && innerSize.X > 0)
            context.Canvas.Draw(new AnsiChar('▲', style.ScrollIndicatorStyle ?? default), innerOrigin.X + innerSize.X - 1, innerOrigin.Y, context.ZIndex + 1);

        if (_scrollOffset + visibleCapacity < count && innerSize.X > 0)
            context.Canvas.Draw(new AnsiChar('▼', style.ScrollIndicatorStyle ?? default), innerOrigin.X + innerSize.X - 1, innerOrigin.Y + innerSize.Y - 1, context.ZIndex + 1);
    }

    private void RenderHorizontal(
        RenderContext      context,
        Point2D            innerOrigin,
        Size2D             innerSize,
        int                count,
        SelectionListStyle style,
        string?            cursorInd,
        string?            selInd,
        string?            unselInd,
        int                cursorLen,
        int                indLen,
        bool               isFocused,
        bool               isEnabled
    ) {
        var itemGap  = Math.Max(2, style.ItemGap);
        var active   = _activeIndex.Value;
        var y        = innerOrigin.Y;
        var currentX = innerOrigin.X;

        for (var i = 0; i < count; i++) {
            if (currentX >= innerOrigin.X + innerSize.X)
                break;

            var item        = Items[i];
            var isSelected  = IsSelectedAt(i);
            var isActive    = isFocused && i == active;
            var isHovered   = item.IsHovered.Value;
            var itemEnabled = isEnabled && item.IsEnabled;

            var rowStyle = !itemEnabled
                ? style.ItemDisabledStyle
                : isSelected && (isActive || isHovered)
                    ? style.ItemSelectedActiveStyle ?? style.ItemSelectedStyle
                    : isActive || isHovered
                        ? isActive ? style.ItemActiveStyle : style.ItemHoverStyle
                        : isSelected
                            ? style.ItemSelectedStyle
                            : style.ItemNormalStyle;

            var startX = currentX;

            // 1. Draw Cursor Indicator
            if (cursorLen > 0) {
                if (isActive && cursorInd != null) {
                    var cStyle = style.CursorStyle ?? rowStyle ?? default;
                    context.Canvas.Draw(new AnsiString(cursorInd, cStyle), currentX, y, context.ZIndex);
                }
                else {
                    context.Canvas.Draw(new AnsiString(new string(' ', cursorLen), rowStyle ?? default), currentX, y, context.ZIndex);
                }

                currentX += cursorLen;
            }

            // 2. Draw Selection Indicator
            if (indLen > 0) {
                var indGlyph = isSelected ? selInd : unselInd;
                var indStyle = isSelected ? style.SelectedIndicatorStyle : style.UnselectedIndicatorStyle;

                if (!string.IsNullOrEmpty(indGlyph))
                    context.Canvas.Draw(new AnsiString(indGlyph, indStyle ?? rowStyle ?? default), currentX, y, context.ZIndex);

                currentX += indLen;
            }

            // 3. Draw Item Content (or Label & Description)
            if (item.Content != null) {
                var contentDesired = item.Content.Measure(new LayoutContext(new Size2D(Math.Max(0, innerOrigin.X + innerSize.X - currentX), 1), context.Size));
                var childW         = Math.Max(0, contentDesired.X);
                var childOffset    = new Point2D(currentX - context.Origin.X, y - context.Origin.Y);
                var childSize      = new Size2D(childW, 1);

                using (context.PushScope(childOffset, new Rect2D(Point2D.Zero, childSize), contextArea: new Rect2D(Point2D.Zero, childSize))) {
                    item.Content.Render(context, childSize);
                }

                currentX += childW;
            }
            else {
                // Draw Item Label
                var labelStyle = item.CustomStyle.HasValue
                    ? rowStyle?.With(item.CustomStyle.Value) ?? item.CustomStyle.Value
                    : rowStyle                               ?? default;

                context.Canvas.Draw(DropdownButton.ComposeWithBaseStyle(item.Label, labelStyle), currentX, y, context.ZIndex);
                currentX += item.Label.Length;

                // 4. Draw Optional Description
                if (!string.IsNullOrEmpty(item.Description)) {
                    var descStyle = style.DescriptionStyle ?? rowStyle ?? default;
                    context.Canvas.Draw(new AnsiString(" - " + item.Description, descStyle), currentX, y, context.ZIndex);
                    currentX += 3 + item.Description.Length;
                }
            }

            var itemWidth = currentX - startX;

            // Register hit target for this item chip
            var itemCapture  = item;
            var indexCapture = i;

            context.RegisterHitTarget(
                itemCapture.HitTargetToken,
                new Rect2D(new Point2D(startX - context.Origin.X, y - context.Origin.Y), new Size2D(itemWidth, 1)),
                HitTestBehavior.OPAQUE,
                isHovered: itemCapture.IsHovered,
                onMouseDown: _ => {
                    if (!itemCapture.IsEnabled || !isEnabled)
                        return;

                    if (!isFocused && AutoFocusOnClick.AsT)
                        Focus();

                    _activeIndex.Value = indexCapture;
                },
                onClick: _ => {
                    if (!itemCapture.IsEnabled || !isEnabled)
                        return;

                    if (!isFocused && AutoFocusOnClick.AsT)
                        Focus();

                    _activeIndex.Value = indexCapture;
                    ToggleOrSelectAt(indexCapture);
                }
            );

            currentX += itemGap;
        }
    }
}

/// <summary>
///     A non-generic <see cref="SelectionList{T}" /> specialized for string items, providing
///     convenient factory methods.
/// </summary>
public class SelectionList : SelectionList<string> {

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectionList" /> class from string items.
    /// </summary>
    public SelectionList(
        IEnumerable<string>  items,
        SelectionMode        mode        = SelectionMode.SINGLE,
        SelectionOrientation orientation = SelectionOrientation.VERTICAL,
        SelectionListStyle?  style       = null
    ) : base(items, mode: mode, orientation: orientation, style: style) { }

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectionList" /> class from parameter
    ///     items.
    /// </summary>
    public SelectionList(params string[] items) : this((IEnumerable<string>)items) { }

    /// <summary>
    ///     Creates a single-selection radio button list.
    /// </summary>
    public static SelectionList Radio(params string[] items) => new(items, SelectionMode.SINGLE, SelectionOrientation.VERTICAL, SelectionListStyle.Radio);

    /// <summary>
    ///     Creates a multiple-selection checkbox list.
    /// </summary>
    public static SelectionList Checkbox(params string[] items) => new(items, SelectionMode.MULTIPLE, SelectionOrientation.VERTICAL, SelectionListStyle.Checkbox);

    /// <summary>
    ///     Creates a generic single-selection radio button list.
    /// </summary>
    public static SelectionList<T> Radio<T>(IEnumerable<SelectionItem<T>> items) => new(items, SelectionMode.SINGLE, SelectionOrientation.VERTICAL, SelectionListStyle.Radio);

    /// <summary>
    ///     Creates a generic multiple-selection checkbox list.
    /// </summary>
    public static SelectionList<T> Checkbox<T>(IEnumerable<SelectionItem<T>> items) => new(items, SelectionMode.MULTIPLE, SelectionOrientation.VERTICAL, SelectionListStyle.Checkbox);

    /// <summary>
    ///     Creates a selection list composed of custom UI elements.
    /// </summary>
    public static SelectionList<IElement> FromElements(params IElement[] elements) => new(elements.Select(e => new SelectionItem<IElement>(e, e)));

    /// <summary>
    ///     Creates a selection list composed of custom UI elements.
    /// </summary>
    public static SelectionList<IElement> FromElements(
        IEnumerable<IElement> elements,
        SelectionMode         mode        = SelectionMode.SINGLE,
        SelectionOrientation  orientation = SelectionOrientation.VERTICAL,
        SelectionListStyle?   style       = null
    ) =>
        new(elements.Select(e => new SelectionItem<IElement>(e, e)), mode, orientation, style);
}

/// <summary>
///     Alias for <see cref="SelectionList{T}" /> representing an item selection element.
/// </summary>
public class ItemSelection<T> : SelectionList<T> {

    /// <summary>
    ///     Initializes a new instance of the <see cref="ItemSelection{T}" /> class.
    /// </summary>
    public ItemSelection(
        IEnumerable<SelectionItem<T>> items,
        SelectionMode                 mode        = SelectionMode.SINGLE,
        SelectionOrientation          orientation = SelectionOrientation.VERTICAL,
        SelectionListStyle?           style       = null
    ) : base(items, mode, orientation, style) { }

    /// <summary>
    ///     Initializes a new instance of the <see cref="ItemSelection{T}" /> class with parameter
    ///     items.
    /// </summary>
    public ItemSelection(params SelectionItem<T>[] items) : base((IEnumerable<SelectionItem<T>>)items) { }
}

/// <summary>
///     Alias for non-generic <see cref="SelectionList" />.
/// </summary>
public class ItemSelection : SelectionList {

    /// <summary>
    ///     Initializes a new instance of the <see cref="ItemSelection" /> class.
    /// </summary>
    public ItemSelection(params string[] items) : base(items) { }

    /// <summary>
    ///     Initializes a new instance of the <see cref="ItemSelection" /> class.
    /// </summary>
    public ItemSelection(
        IEnumerable<string>  items,
        SelectionMode        mode        = SelectionMode.SINGLE,
        SelectionOrientation orientation = SelectionOrientation.VERTICAL,
        SelectionListStyle?  style       = null
    ) : base(items, mode, orientation, style) { }

    /// <summary>
    ///     Creates an item selection element composed of custom UI elements.
    /// </summary>
    public new static SelectionList<IElement> FromElements(params IElement[] elements) => SelectionList.FromElements(elements);

    /// <summary>
    ///     Creates an item selection element composed of custom UI elements.
    /// </summary>
    public new static SelectionList<IElement> FromElements(
        IEnumerable<IElement> elements,
        SelectionMode         mode        = SelectionMode.SINGLE,
        SelectionOrientation  orientation = SelectionOrientation.VERTICAL,
        SelectionListStyle?   style       = null
    ) =>
        SelectionList.FromElements(elements, mode, orientation, style);
}