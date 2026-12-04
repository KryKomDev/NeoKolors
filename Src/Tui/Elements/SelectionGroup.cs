// NeoKolors
// Copyright (c) krystof 2026

using Metriks;
using NeoKolors.Console;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     A composite focus and selection container that manages keyboard focus traversal,
///     roving highlights, and selection state among its child elements.
///     Supports arrow and tab navigation, single and multiple selection modes, mouse
///     targeting,
///     and works with any element implementing <see cref="IHighlightableElement" />,
///     <see cref="ISelectableElement" />, or <see cref="SelectableItem" />.
/// </summary>
public class SelectionGroup : IFocusGroup {
    private readonly Signal<int>               _highlightedIndex = new(-1);
    private readonly Signal<int>               _selectedIndex    = new(-1);
    private readonly Signal<IReadOnlySet<int>> _selectedIndices  = new(new HashSet<int>());
    private readonly Signal<bool>              _isFocused        = new(false);
    private readonly IReadOnlyList<IElement>?  _explicitItems;

    /// <summary>
    ///     Optional custom layout container hosting the items (e.g. <see cref="Flex" />,
    ///     <see cref="Grid" />, or <see cref="Border" />).
    /// </summary>
    public IElement? Content { get; init; }

    /// <summary>The collection of selectable child items managed by this group.</summary>
    public Bindable<IReadOnlyList<IElement>> Items { get; init; }

    /// <summary>Index of the currently highlighted element, or -1 if none.</summary>
    public Bindable<int> HighlightedIndex {
        get => _highlightedIndex;
        init {
            if (value.AsT >= 0)
                SetHighlightedIndex(value.AsT, SelectOnHighlight.AsT);
            else
                _highlightedIndex.Value = -1;
        }
    }

    int IFocusGroup.HighlightedIndex {
        get => _highlightedIndex.Value;
        set => SetHighlightedIndex(value, SelectOnHighlight.AsT);
    }

    /// <summary>The currently highlighted element, or null if none.</summary>
    public IElement? HighlightedElement {
        get {
            var items = SelectableItems;
            var idx   = _highlightedIndex.Value;

            return idx >= 0 && idx < items.Count ? items[idx] : null;
        }
    }

    /// <summary>Index of the selected element in single selection mode, or -1 if none.</summary>
    public Bindable<int> SelectedIndex {
        get => _selectedIndex;
        init {
            _selectedIndex.Value = value.AsT;

            if (value.AsT >= 0) {
                SetItemSelected(value.AsT, true);
                _selectedIndices.Value = new HashSet<int> { value.AsT };
            }
        }
    }

    /// <summary>Set of selected indices in multiple selection mode.</summary>
    public Bindable<IReadOnlySet<int>> SelectedIndices {
        get => _selectedIndices;
        init => _selectedIndices.Value = value.AsT;
    }

    /// <summary>Selection mode behavior (single, multiple, or none).</summary>
    public Bindable<SelectionMode> SelectionMode { get; init; } = Elements.SelectionMode.SINGLE;

    /// <summary>Layout and primary navigation orientation (vertical or horizontal).</summary>
    public Bindable<SelectionOrientation> Orientation { get; init; } = SelectionOrientation.VERTICAL;

    /// <summary>Which keyboard keys traverse items within this group.</summary>
    public Bindable<GroupNavigationKeys> NavigationKeys { get; init; } = GroupNavigationKeys.ARROWS;

    /// <summary>Whether navigation wraps around upon reaching the boundary.</summary>
    public Bindable<bool> WrapNavigation { get; init; } = true;

    /// <summary>Whether navigating / highlighting an item automatically selects it.</summary>
    public Bindable<bool> SelectOnHighlight { get; init; } = false;

    /// <summary>
    ///     Whether the highlighted item's highlight state is cleared when the group loses
    ///     focus.
    /// </summary>
    public Bindable<bool> ClearHighlightOnBlur { get; init; } = false;

    /// <summary>
    ///     Vertical or horizontal gap in cells between items when rendered directly without
    ///     custom content.
    /// </summary>
    public Bindable<int> Gap { get; init; } = 0;

    /// <summary>Whether this selection group is enabled and accepts interaction.</summary>
    public Bindable<bool> IsEnabled { get; init; } = true;

    /// <summary>
    ///     Whether children should be individually exposed in the outer tab sequence. Default
    ///     is false (group is 1 tab stop).
    /// </summary>
    public bool ExposeChildrenToTabSequence { get; init; } = false;

    /// <inheritdoc />
    public bool HasFocus => _isFocused.Value;

    /// <inheritdoc />
    public bool IsFocusable => IsEnabled.AsT && SelectableItems.Count > 0;

    /// <inheritdoc />
    public int TabIndex { get; init; } = 0;

    /// <inheritdoc />
    public bool CanReceiveFocus => IsEnabled.AsT && SelectableItems.Count > 0;

    /// <summary>Gets the collection of selectable child elements managed by this group.</summary>
    public IReadOnlyList<IElement> SelectableItems {
        get {
            if (_explicitItems != null)
                return _explicitItems;

            var items = Items.AsT;

            if (items is { Count: > 0 })
                return items;

            if (Content != null) {
                var discovered = new List<IElement>();
                DiscoverSelectableItems(Content, discovered);

                return discovered;
            }

            return [];
        }
    }

    /// <summary>Fired when the highlighted item changes (index, element).</summary>
    public event Action<int, IElement?>? HighlightChanged;

    /// <summary>Fired when the selection changes (index, element).</summary>
    public event Action<int, IElement?>? SelectionChanged;

    /// <summary>Fired when Enter is pressed on an active item.</summary>
    public event Action<int, IElement?>? Submitted;

    public SelectionGroup(params IElement[] items) : this((IReadOnlyList<IElement>)items) { }

    public SelectionGroup(IReadOnlyList<IElement> items) {
        _explicitItems = items ?? [];
        Items          = _explicitItems;
    }

    public SelectionGroup(IElement content) {
        Content = content ?? throw new ArgumentNullException(nameof(content));
    }

    public SelectionGroup(IElement content, IReadOnlyList<IElement> items) {
        Content        = content ?? throw new ArgumentNullException(nameof(content));
        _explicitItems = items   ?? [];
        Items          = _explicitItems;
    }

    private static void DiscoverSelectableItems(IElement? root, List<IElement> results) {
        if (root == null)
            return;

        if (root is ISelectableElement or IHighlightableElement or IFocusableElement and not IFocusGroup) {
            results.Add(root);

            return;
        }

        if (root is IElementContainer container)
            foreach (var child in container.GetChildren())
                DiscoverSelectableItems(child, results);
    }

    private void SetItemHighlighted(int index, bool highlighted) {
        var items = SelectableItems;

        if (index < 0 || index >= items.Count)
            return;

        var item = items[index];

        if (item is IHighlightableElement h) {
            h.SetHighlighted(highlighted);
        }
        else if (item is IFocusableElement f) {
            if (highlighted)
                f.Focus();
            else
                f.Blur();
        }
    }

    private void SetItemSelected(int index, bool selected) {
        var items = SelectableItems;

        if (index < 0 || index >= items.Count)
            return;

        var item = items[index];

        if (item is ISelectableElement s)
            s.SetSelected(selected);
    }

    /// <summary>
    ///     Selects or toggles the item at the specified index.
    /// </summary>
    public void SelectItem(int index, bool toggle = false) {
        var items = SelectableItems;

        if (index < 0 || index >= items.Count)
            return;

        var mode = SelectionMode.AsT;

        if (mode == Elements.SelectionMode.SINGLE) {
            var prev = _selectedIndex.Value;

            if (prev != index && prev >= 0 && prev < items.Count)
                SetItemSelected(prev, false);

            _selectedIndex.Value   = index;
            _selectedIndices.Value = new HashSet<int> { index };
            SetItemSelected(index, true);
            SelectionChanged?.Invoke(index, items[index]);
        }
        else if (mode == Elements.SelectionMode.MULTIPLE) {
            var currentSet = new HashSet<int>(_selectedIndices.Value);
            var isSelected = currentSet.Contains(index);

            if (toggle && isSelected) {
                currentSet.Remove(index);
                SetItemSelected(index, false);
            }
            else {
                currentSet.Add(index);
                SetItemSelected(index, true);
            }

            _selectedIndices.Value = currentSet;
            _selectedIndex.Value   = index;
            SelectionChanged?.Invoke(index, items[index]);
        }
    }

    private void SetHighlightedIndex(int nextIndex, bool triggerSelection) {
        var items = SelectableItems;

        if (items.Count == 0) {
            _highlightedIndex.Value = -1;

            return;
        }

        var prev = _highlightedIndex.Value;

        if (prev == nextIndex && nextIndex >= 0)
            return;

        if (prev >= 0 && prev < items.Count)
            SetItemHighlighted(prev, false);

        _highlightedIndex.Value = nextIndex;

        if (nextIndex >= 0 && nextIndex < items.Count) {
            SetItemHighlighted(nextIndex, true);

            if (triggerSelection)
                SelectItem(nextIndex, false);

            HighlightChanged?.Invoke(nextIndex, items[nextIndex]);
        }
        else {
            HighlightChanged?.Invoke(-1, null);
        }
    }

    /// <inheritdoc />
    public bool MoveHighlight(FocusDirection direction) {
        var items = SelectableItems;

        if (items.Count == 0)
            return false;

        var cur   = _highlightedIndex.Value;
        var count = items.Count;
        int target;

        switch (direction) {
            case FocusDirection.FIRST: target = 0; break;

            case FocusDirection.LAST: target = count - 1; break;

            case FocusDirection.NEXT:
            case FocusDirection.DOWN:
            case FocusDirection.RIGHT: {
                if (cur < 0)
                    target = 0;
                else if (cur + 1 < count)
                    target = cur + 1;
                else if (WrapNavigation.AsT)
                    target = 0;
                else
                    return false;

                break;
            }

            case FocusDirection.PREVIOUS:
            case FocusDirection.UP:
            case FocusDirection.LEFT: {
                if (cur < 0)
                    target = count - 1;
                else if (cur > 0)
                    target = cur - 1;
                else if (WrapNavigation.AsT)
                    target = count - 1;
                else
                    return false;

                break;
            }

            default: return false;
        }

        SetHighlightedIndex(target, SelectOnHighlight.AsT);

        return true;
    }

    /// <inheritdoc />
    public void Focus() {
        if (!IsEnabled.AsT || SelectableItems.Count == 0)
            return;

        _isFocused.Value = true;
        var items = SelectableItems;

        var target = _highlightedIndex.Value;

        if (target < 0 || target >= items.Count) {
            if (_selectedIndex.Value >= 0 && _selectedIndex.Value < items.Count)
                target = _selectedIndex.Value;
            else
                target = 0;
        }

        SetHighlightedIndex(target, SelectOnHighlight.AsT);
    }

    /// <inheritdoc />
    public void Blur() {
        _isFocused.Value = false;
        var items = SelectableItems;

        if (ClearHighlightOnBlur.AsT) {
            if (_highlightedIndex.Value >= 0 && _highlightedIndex.Value < items.Count)
                SetItemHighlighted(_highlightedIndex.Value, false);

            _highlightedIndex.Value = -1;
        }
        else {
            // Keep highlight index for visual memory, but blur child focusable if active
            var active = HighlightedElement;

            if (active is IFocusableElement f)
                f.Blur();
        }
    }

    private static bool TryDelegateKey(IElement? element, KeyEventArgs args) {
        if (element == null)
            return false;

        if (element is IFocusableElement { HasFocus: true } f)
            if (f.HandleKey(args))
                return true;

        if (element is IElementContainer container)
            foreach (var child in container.GetChildren())
                if (TryDelegateKey(child, args))
                    return true;

        return false;
    }

    /// <inheritdoc />
    public bool HandleKey(KeyEventArgs args) {
        if (!IsEnabled.AsT || args.Up)
            return false;

        var items = SelectableItems;

        if (items.Count == 0)
            return false;

        // 1. Delegate to active child's inner control first
        var active = HighlightedElement;

        if (active != null && TryDelegateKey(active, args))
            return true;

        var navKeys    = NavigationKeys.AsT;
        var isVertical = Orientation.AsT == SelectionOrientation.VERTICAL;

        // 2. Tab navigation handling within group
        if (args.Key == KeyCode.TAB) {
            if (navKeys is GroupNavigationKeys.ARROWS_AND_TAB or GroupNavigationKeys.TAB) {
                var dir = args.Modifiers.HasFlag(KeyModifiers.SHIFT)
                    ? FocusDirection.PREVIOUS
                    : FocusDirection.NEXT;

                return MoveHighlight(dir);
            }

            // GroupNavigationKeys.ARROWS: let Tab exit the group
            return false;
        }

        // 3. Arrow navigation
        if (navKeys is GroupNavigationKeys.ARROWS or GroupNavigationKeys.ARROWS_AND_TAB)
            switch (args.Key) {
                case KeyCode.ARROW_DOWN:
                    if (isVertical)
                        return MoveHighlight(FocusDirection.DOWN);

                    break;

                case KeyCode.ARROW_UP:
                    if (isVertical)
                        return MoveHighlight(FocusDirection.UP);

                    break;

                case KeyCode.ARROW_RIGHT:
                    if (!isVertical)
                        return MoveHighlight(FocusDirection.RIGHT);

                    break;

                case KeyCode.ARROW_LEFT:
                    if (!isVertical)
                        return MoveHighlight(FocusDirection.LEFT);

                    break;
            }

        // 4. Boundary jumps
        switch (args.Key) {
            case KeyCode.HOME: return MoveHighlight(FocusDirection.FIRST);

            case KeyCode.END: return MoveHighlight(FocusDirection.LAST);

            case KeyCode.SPACE: {
                if (_highlightedIndex.Value >= 0 && _highlightedIndex.Value < items.Count) {
                    SelectItem(_highlightedIndex.Value, SelectionMode.AsT == Elements.SelectionMode.MULTIPLE);

                    return true;
                }

                return false;
            }

            case KeyCode.ENTER: {
                if (_highlightedIndex.Value >= 0 && _highlightedIndex.Value < items.Count) {
                    var idx  = _highlightedIndex.Value;
                    var item = items[idx];
                    SelectItem(idx, false);
                    Submitted?.Invoke(idx, item);

                    if (item is Button b)
                        b.OnClick.AsT?.Invoke(
                            new ElementMouseEventArgs(
                                MouseButton.LEFT,
                                Point2D.Zero,
                                Point2D.Zero,
                                KeyModifiers.NONE,
                                false,
                                true,
                                true,
                                false,
                                false,
                                b,
                                true
                            )
                        );
                    else if (item is SelectableItem si)
                        si.OnClick?.Invoke();

                    return true;
                }

                return false;
            }
        }

        return false;
    }

    public Size2D Measure(LayoutContext context) {
        if (Content != null)
            return Content.Measure(context);

        var items = SelectableItems;

        if (items.Count == 0)
            return Size2D.Zero;

        var isVertical = Orientation.AsT == SelectionOrientation.VERTICAL;
        var gap        = Gap.AsT;
        var maxW       = 0;
        var totalH     = 0;
        var totalW     = 0;
        var maxH       = 0;

        for (var i = 0; i < items.Count; i++) {
            var s = items[i].Measure(context);

            if (isVertical) {
                if (s.X > maxW)
                    maxW = s.X;

                totalH += s.Y;

                if (i > 0)
                    totalH += gap;
            }
            else {
                if (s.Y > maxH)
                    maxH = s.Y;

                totalW += s.X;

                if (i > 0)
                    totalW += gap;
            }
        }

        return isVertical ? new Size2D(maxW, totalH) : new Size2D(totalW, maxH);
    }

    public void Render(RenderContext context, Size2D parent) {
        if (parent.X <= 0 || parent.Y <= 0)
            return;

        if (Content != null) {
            Content.Render(context, parent);

            return;
        }

        var items = SelectableItems;

        if (items.Count == 0)
            return;

        var isVertical = Orientation.AsT == SelectionOrientation.VERTICAL;
        var gap        = Gap.AsT;
        var offset     = 0;

        for (var i = 0; i < items.Count; i++) {
            var item      = items[i];
            var itemIndex = i;
            var desired   = item.Measure(new LayoutContext(parent, parent));

            if (isVertical) {
                var itemH = Math.Max(1, desired.Y);

                using (context.PushOffset(new Point2D(0, offset))) {
                    context.RegisterHitTarget(
                        item,
                        new Rect2D(0, 0, parent.X, itemH),
                        HitTestBehavior.OPAQUE,
                        _ => {
                            Focus();
                            SetHighlightedIndex(itemIndex, true);
                        },
                        _ => {
                            SetHighlightedIndex(itemIndex, SelectOnHighlight.AsT);
                        }
                    );

                    item.Render(context, new Size2D(parent.X, itemH));
                }

                offset += itemH + gap;

                if (offset >= parent.Y)
                    break;
            }
            else {
                var itemW = Math.Max(1, desired.X);

                using (context.PushOffset(new Point2D(offset, 0))) {
                    context.RegisterHitTarget(
                        item,
                        new Rect2D(0, 0, itemW, parent.Y),
                        HitTestBehavior.OPAQUE,
                        _ => {
                            Focus();
                            SetHighlightedIndex(itemIndex, true);
                        },
                        _ => {
                            SetHighlightedIndex(itemIndex, SelectOnHighlight.AsT);
                        }
                    );

                    item.Render(context, new Size2D(itemW, parent.Y));
                }

                offset += itemW + gap;

                if (offset >= parent.X)
                    break;
            }
        }
    }

    public IEnumerable<IElement> GetChildren() {
        if (Content != null)
            yield return Content;
        else
            foreach (var item in SelectableItems)
                yield return item;
    }
}