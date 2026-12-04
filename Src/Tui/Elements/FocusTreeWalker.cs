// NeoKolors
// Copyright (c) krystof 2026

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Traverses UI element hierarchies to discover, sort, and resolve focusable elements.
/// </summary>
public static class FocusTreeWalker {

    /// <summary>
    ///     Recursively collects all active, eligible <see cref="IFocusableElement" /> instances
    ///     from the specified element tree.
    /// </summary>
    /// <param name="root">The root element to begin traversal from.</param>
    /// <param name="results">The list where discovered elements will be appended.</param>
    public static void CollectFocusables(IElement? root, List<IFocusableElement> results) {
        if (root == null)
            return;

        if (root is IFocusableElement { CanReceiveFocus: true, IsFocusable: true } focusable) {
            results.Add(focusable);

            // If root is an IFocusGroup that manages its own internal focus/selection,
            // do not flatten its internal children into the global tab sequence
            if (root is IFocusGroup { ExposeChildrenToTabSequence: false })
                return;
        }

        if (root is IElementContainer container)
            foreach (var child in container.GetChildren())
                CollectFocusables(child, results);
    }

    /// <summary>
    ///     Collects and sorts focusable elements according to standard tab order:
    ///     elements with <c>TabIndex &gt; 0</c> in ascending order first, followed by
    ///     <c>TabIndex == 0</c> in document order.
    ///     Elements with negative <c>TabIndex &lt; 0</c> are excluded from tab sequence.
    /// </summary>
    /// <param name="root">The root element to search.</param>
    /// <returns>A sorted list of focusable elements eligible for tab navigation.</returns>
    public static List<IFocusableElement> GetSortedTabSequence(IElement? root) {
        var raw = new List<IFocusableElement>();
        CollectFocusables(root, raw);

        if (raw.Count <= 1) {
            if (raw.Count == 1 && raw[0].TabIndex < 0)
                raw.Clear();

            return raw;
        }

        // Filter out negative TabIndices
        var eligible = new List<IFocusableElement>(raw.Count);

        for (var i = 0; i < raw.Count; i++)
            if (raw[i].TabIndex >= 0)
                eligible.Add(raw[i]);

        // Stable sort: positive TabIndex first in ascending order, then TabIndex == 0 preserving document order
        return [
            .. eligible
                .OrderBy(e => e.TabIndex > 0 ? 0 : 1)
                .ThenBy(e => e.TabIndex  > 0 ? e.TabIndex : 0)
        ];
    }

    /// <summary>
    ///     Resolves the next focusable element in the specified direction relative to
    ///     <paramref name="current" />.
    /// </summary>
    public static IFocusableElement? FindNext(
        IElement?           root,
        IFocusableElement?  current,
        FocusDirection      direction,
        FocusNavigationMode mode = FocusNavigationMode.CYCLE
    ) {
        if (root == null)
            return null;

        var sequence = GetSortedTabSequence(root);

        if (sequence.Count == 0)
            return null;

        switch (direction) {
            case FocusDirection.FIRST: return sequence[0];

            case FocusDirection.LAST: return sequence[^1];

            case FocusDirection.NEXT:
            case FocusDirection.DOWN:
            case FocusDirection.RIGHT: {
                if (current == null)
                    return sequence[0];

                var idx = sequence.IndexOf(current);

                if (idx >= 0) {
                    if (idx + 1 < sequence.Count)
                        return sequence[idx + 1];

                    return mode == FocusNavigationMode.CYCLE ? sequence[0] : null;
                }

                return sequence[0];
            }

            case FocusDirection.PREVIOUS:
            case FocusDirection.UP:
            case FocusDirection.LEFT: {
                if (current == null)
                    return sequence[^1];

                var idx = sequence.IndexOf(current);

                if (idx >= 0) {
                    if (idx > 0)
                        return sequence[idx - 1];

                    return mode == FocusNavigationMode.CYCLE ? sequence[^1] : null;
                }

                return sequence[^1];
            }

            default: return null;
        }
    }

    /// <summary>
    ///     Finds the first eligible focusable element in the element tree.
    /// </summary>
    public static IFocusableElement? FindFirst(IElement? root) {
        if (root == null)
            return null;

        var sequence = GetSortedTabSequence(root);

        return sequence.Count > 0 ? sequence[0] : null;
    }

    /// <summary>
    ///     Finds the last eligible focusable element in the element tree.
    /// </summary>
    public static IFocusableElement? FindLast(IElement? root) {
        if (root == null)
            return null;

        var sequence = GetSortedTabSequence(root);

        return sequence.Count > 0 ? sequence[^1] : null;
    }
}