// NeoKolors
// Copyright (c) krystof 2026

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Defines a logical focus boundary or trapping scope within the UI tree.
/// </summary>
public class FocusScope {
    /// <summary>
    ///     Gets or sets the container element defining the boundary of this scope.
    ///     If null, the entire root visual tree is used.
    /// </summary>
    public IElement? Root { get; set; }

    /// <summary>
    ///     Gets or sets how navigation behaves at the boundaries of this scope.
    ///     Default is <see cref="FocusNavigationMode.CYCLE" />.
    /// </summary>
    public FocusNavigationMode NavigationMode { get; set; } = FocusNavigationMode.CYCLE;

    /// <summary>
    ///     Gets or sets whether focus is trapped strictly within this scope.
    ///     When true, navigation cannot escape this scope (e.g. for modal popups).
    /// </summary>
    public bool TrapFocus { get; set; } = false;

    /// <summary>
    ///     Gets or sets whether the first focusable element is automatically focused upon entering
    ///     this scope.
    ///     Default is true.
    /// </summary>
    public bool AutoFocusFirst { get; set; } = true;

    /// <summary>
    ///     Gets or sets whether the element focused prior to entering this scope is restored when
    ///     exiting.
    ///     Default is true.
    /// </summary>
    public bool RestoreFocusOnExit { get; set; } = true;

    /// <summary>
    ///     Stores the element that had focus before this scope was activated.
    /// </summary>
    public IFocusableElement? PreviousFocusedElement { get; set; }

    public FocusScope(
        IElement?           root               = null,
        FocusNavigationMode navigationMode     = FocusNavigationMode.CYCLE,
        bool                trapFocus          = false,
        bool                autoFocusFirst     = true,
        bool                restoreFocusOnExit = true
    ) {
        Root               = root;
        NavigationMode     = navigationMode;
        TrapFocus          = trapFocus;
        AutoFocusFirst     = autoFocusFirst;
        RestoreFocusOnExit = restoreFocusOnExit;
    }
}