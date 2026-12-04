// NeoKolors
// Copyright (c) 2026 KryKom

using System.Text;
using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;
using NeoKolors.Tui.Lifecycle.Apps;

namespace NeoKolors.Tools.NKFont;

public sealed class EditorApp {
    public FontProject Project => State.Project;
    public EditorState State   { get; }

    private readonly AppLifecycleHost           _host;
    private readonly HitMap                     _hitMap;
    private readonly ElementsMouseDispatcher    _mouseDispatcher;
    private readonly ElementsKeyboardDispatcher _keyboardDispatcher;
    private readonly ThrottledAppLoopStrategy   _loopStrategy;
    private readonly NKAppView                  _view;
    private          EditorTab                  _lastBuiltTab;
    private          ModalDialogType            _lastBuiltModal;
    private          Point2D?                   _lastMousePos;
    private          bool                       _inMouseDispatch;
    private          bool                       _refreshingHover;

    public EditorApp(string fontPath) : this(fontPath, null) { }

    internal EditorApp(string fontPath, string? recentProjectsFilePath) {
        var project = FontProject.Load(fontPath);
        State = new EditorState(project, recentProjectsFilePath);

        var initialSize = NKConsole.WindowSize;

        if (initialSize.X < 40 || initialSize.Y < 15)
            initialSize = new Size2D(100, 32);

        var screen = new NKCharScreen(initialSize);
        _hitMap          = new HitMap();
        _mouseDispatcher = new ElementsMouseDispatcher();

        _keyboardDispatcher = new ElementsKeyboardDispatcher {
            EnableDirectionalNavigation = false
        };

        _mouseDispatcher.KeyboardDispatcher = _keyboardDispatcher;

        State.TabChanged += tab => {
            State.CloseDropdowns();

            if (tab == EditorTab.CONFIG) {
                _keyboardDispatcher.SetFocus(State.ConfigNameInput);
            }
            else if (tab == EditorTab.GLYPH_MAP) {
                State.SyncSelectedGlyphConfigInputs();
                State.MapConfigPaneFocused = false;
                _keyboardDispatcher.SetFocus(State.LastMapLeftFocus ?? State.MapListFocusHost);
            }
            else if (tab == EditorTab.GLYPH_EDITOR) {
                State.RefreshFileTree();
                State.EditorCanvasPaneFocused = State.SelectedFile != null;

                _keyboardDispatcher.SetFocus(
                    State.EditorCanvasPaneFocused
                        ? State.LastEditorRightFocus ?? State.EditorCanvasFocusHost
                        : State.LastEditorLeftFocus  ?? State.FileTreeView
                );
            }
            else if (tab == EditorTab.PREVIEW) {
                _keyboardDispatcher.SetFocus(State.PreviewTextInput);
            }
            else {
                _keyboardDispatcher.ClearFocus();
            }
        };

        State.FileActivated += _ => {
            State.EditorCanvasPaneFocused = true;
            _keyboardDispatcher.SetFocus(State.EditorCanvasFocusHost);
        };

        State.ModalRecentSubmitted += () => ModalsView.TryOpenProject(State);
        State.RequestFocus         += elem => _keyboardDispatcher.SetFocus(elem);

        _host = new AppLifecycleHost();

        _loopStrategy = new ThrottledAppLoopStrategy {
            ActiveFps           = 60,
            BackgroundFps       = 10,
            RenderOnlyWhenDirty = false
        };

        _view                           = new NKAppView(BuildUi(), screen, _hitMap);
        _keyboardDispatcher.RootElement = _view.RootElement;
        _lastBuiltTab                   = State.ActiveTab;
        _lastBuiltModal                 = State.Modal;

        if (State.ActiveTab == EditorTab.CONFIG)
            _keyboardDispatcher.SetFocus(State.ConfigNameInput);

        // Window resize & post-render hover sync
        _view.BeforeRender += () => {
            var winSize = NKConsole.WindowSize;

            if (winSize != screen.Size && winSize is { X: > 20, Y: > 10 }) {
                screen.Resize(winSize);
                _host.NotifyWindowResized(winSize.X, winSize.Y);
                RebuildUi();
            }
        };

        _view.AfterRender += () => {
            if (_lastMousePos.HasValue && !_refreshingHover) {
                _refreshingHover = true;

                try {
                    if (_mouseDispatcher.RefreshHover(_hitMap, _lastMousePos.Value)) {
                        _view.Invalidate();
                        _loopStrategy.SignalWakeup();
                    }
                }
                finally {
                    _refreshingHover = false;
                }
            }
        };

        _mouseDispatcher.VisualStateChanged += () => {
            if (!_inMouseDispatch && !_refreshingHover) {
                _view.Invalidate();
                _loopStrategy.SignalWakeup();
            }
        };

        // Wire inputs
        NKConsole.Mouse    += OnMouse;
        NKConsole.Key      += OnKey;
        NKConsole.FocusIn  += () => _host.NotifyFocusChanged(true);
        NKConsole.FocusOut += () => _host.NotifyFocusChanged(false);

        _keyboardDispatcher.FocusChanged += elem => {
            if (State.ActiveTab == EditorTab.CONFIG && elem != null) {
                if (ReferenceEquals(elem, State.ConfigNameInput)        ||
                    ReferenceEquals(elem, State.ConfigAuthorInput)      ||
                    ReferenceEquals(elem, State.ConfigLicenseTypeInput) ||
                    ReferenceEquals(elem, State.ConfigLicenseFileInput)
                ) {
                    State.ConfigScrollY.Value = 0;
                }
                else if (ReferenceEquals(elem, State.LeadingInput)       ||
                    ReferenceEquals(elem,      State.LetterSpacingInput) ||
                    ReferenceEquals(elem,      State.LigaturesButton)
                ) {
                    State.ConfigScrollY.Value = Math.Max(0, Math.Min(State.ConfigScrollY.Value, 4));
                }
                else if (ReferenceEquals(elem, State.ProportionModeButton)      ||
                    ReferenceEquals(elem,      State.LetterWidthInput)          ||
                    ReferenceEquals(elem,      State.LetterHeightInput)         ||
                    ReferenceEquals(elem,      State.AlignToGridButton)         ||
                    ReferenceEquals(elem,      State.MonoWordSpacingModeButton) ||
                    ReferenceEquals(elem,      State.MonoWordSpacingInput)      ||
                    ReferenceEquals(elem,      State.KerningButton)             ||
                    ReferenceEquals(elem,      State.WordSpacingInput)
                ) {
                    if (State.ConfigScrollY.Value < 4)
                        State.ConfigScrollY.Value = 6;
                }
                else if (ReferenceEquals(elem, State.DefaultAlignMarkersInput)      ||
                    ReferenceEquals(elem,      State.DefaultMaskInput)              ||
                    ReferenceEquals(elem,      State.DefaultAlignDirectionButton)   ||
                    ReferenceEquals(elem,      State.DefaultAlignCustomCharInput)   ||
                    ReferenceEquals(elem,      State.DefaultAlignReplaceModeButton) ||
                    ReferenceEquals(elem,      State.DefaultAlignReplaceCustomInput)
                ) {
                    if (State.ConfigScrollY.Value < 10)
                        State.ConfigScrollY.Value = 12;
                }
            }
            else if (State.ActiveTab == EditorTab.GLYPH_MAP && elem != null) {
                if (ContainsFocusable(State.MapRightPaneRoot, elem)) {
                    State.MapConfigPaneFocused = true;
                    State.LastMapRightFocus    = elem;

                    if (State.GlyphConfigFieldScrollOffsets.TryGetValue(elem, out var targetOffset))
                        State.GlyphConfigScrollY.Value = Math.Max(0, targetOffset - 2);
                }
                else if (ContainsFocusable(State.MapLeftPaneRoot, elem)) {
                    State.MapConfigPaneFocused = false;
                    State.LastMapLeftFocus     = elem;
                }
            }
            else if (State.ActiveTab == EditorTab.GLYPH_EDITOR && elem != null) {
                if (ContainsFocusable(State.EditorRightPaneRoot, elem)) {
                    State.EditorCanvasPaneFocused = true;
                    State.LastEditorRightFocus    = elem;
                }
                else if (ContainsFocusable(State.EditorLeftPaneRoot, elem)) {
                    State.EditorCanvasPaneFocused = false;
                    State.LastEditorLeftFocus     = elem;
                }
            }
        };

        System.Console.CancelKeyPress += (_, e) => {
            e.Cancel = true;
            HandleExit();
        };
    }

    internal IFocusableElement? FocusedElement => _keyboardDispatcher.FocusedElement;

    internal void DispatchKeyForTest(KeyEventArgs k) => OnKey(k);

    internal void RebuildUiForTest() => RebuildUi();

    private IElement? GetFocusScopeRoot() {
        if (State.Modal != ModalDialogType.NONE)
            return _view.RootElement;

        if (State.PreviewColorsDropdownOpen.Value && State.PreviewColorsDropdownMenu != null)
            return State.PreviewColorsDropdownMenu;

        return GetActivePaneRoot() ?? _view.RootElement;
    }

    private void RebuildUi() {
        var prevFocus   = _keyboardDispatcher.FocusedElement;
        var canPreserve = prevFocus != null && State.ActiveTab == _lastBuiltTab && State.Modal == _lastBuiltModal;
        var prevIdx     = -1;

        if (canPreserve && prevFocus != null) {
            var oldScope = GetFocusScopeRoot();
            var oldSeq   = FocusTreeWalker.GetSortedTabSequence(oldScope);
            prevIdx = oldSeq.IndexOf(prevFocus);
        }

        _view.RootElement               = BuildUi();
        _keyboardDispatcher.RootElement = _view.RootElement;
        _lastBuiltTab                   = State.ActiveTab;
        _lastBuiltModal                 = State.Modal;

        if (canPreserve && prevFocus != null && prevIdx >= 0) {
            var newScope = GetFocusScopeRoot();

            if (!ContainsFocusable(newScope, prevFocus)) {
                var newSeq = FocusTreeWalker.GetSortedTabSequence(newScope);

                if (prevIdx < newSeq.Count && newSeq[prevIdx].GetType() == prevFocus.GetType())
                    _keyboardDispatcher.SetFocus(newSeq[prevIdx]);
            }
        }
    }

    public void Run() {
        try {
            NKConsole.HideCursor();
            NKConsole.EnableAltBuffer();
            NKConsole.ResetModes(EscapeCodes.DecMode.AUTOWRAP);
            NKConsole.InputDriver.Config = NKConsole.InputDriver.Config with { MouseReportLevel = ReportedMouseEvents.ALL };
            NKConsole.StartInputInterception();

            _host.Start();
            RebuildUi();
            _view.Invalidate();
            _loopStrategy.Run(_host, _view);
        }
        finally {
            _host.Stop();
            NKConsole.InputDriver.Config = NKConsole.InputDriver.Config with { MouseReportLevel = ReportedMouseEvents.NONE };
            NKConsole.StopInputInterception();
            NKConsole.SetModes(EscapeCodes.DecMode.AUTOWRAP);
            NKConsole.DisableAltBuffer();
            NKConsole.ShowCursor();
        }
    }

    internal bool ViewIsDirty => _view.IsDirty;

    internal void DispatchMouseForTest(MouseEventArgs m) => OnMouse(m);

    internal void RenderForTest() {
        _view.Render();
        _view.ResetDirty();
    }

    private void OnMouse(MouseEventArgs m) {
        _lastMousePos = m.Position;
        var topNavBefore    = State.ActiveTopNavTab;
        var topNavIdxBefore = State.TopNavHighlightedIndex;
        var hoverChanged    = false;

        void OnVisual() {
            hoverChanged = true;
        }

        _inMouseDispatch                    =  true;
        _mouseDispatcher.VisualStateChanged += OnVisual;

        try {
            _mouseDispatcher.Dispatch(_hitMap, m);
        }
        finally {
            _mouseDispatcher.VisualStateChanged -= OnVisual;
            _inMouseDispatch                    =  false;
        }

        var needsRebuild =
            m.IsPress                                ||
            m.IsRelease                              ||
            m.Button        != MouseButton.RELEASE   ||
            topNavBefore    != State.ActiveTopNavTab ||
            topNavIdxBefore != State.TopNavHighlightedIndex;

        if (needsRebuild) {
            RebuildUi();
            _view.Invalidate();
            _loopStrategy.SignalWakeup();
        }
        else if (hoverChanged) {
            _view.Invalidate();
            _loopStrategy.SignalWakeup();
        }
    }

    private void OnKey(KeyEventArgs k) {
        if (!k.Down)
            return;

        if (State.Modal != ModalDialogType.NONE) {
            if (k.Key == KeyCode.ESCAPE) {
                State.CancelFieldEditing();
                State.Modal               = ModalDialogType.NONE;
                State.PendingAfterConfirm = PendingProjectAction.NONE;
                _keyboardDispatcher.ClearFocus();
                RebuildUi();
                _view.Invalidate();
                _loopStrategy.SignalWakeup();

                return;
            }

            if (State.Modal is ModalDialogType.NEW_GLYPH or ModalDialogType.NEW_FILE
                or ModalDialogType.NEW_PROJECT or ModalDialogType.OPEN_PROJECT or ModalDialogType.SAVE_AS) {
                if (k.Key == KeyCode.ENTER && _keyboardDispatcher.FocusedElement is TextInput) {
                    var handled = State.Modal switch {
                        ModalDialogType.NEW_PROJECT  => ModalsView.TryCreateNewProject(State),
                        ModalDialogType.OPEN_PROJECT => ModalsView.TryOpenProject(State),
                        ModalDialogType.SAVE_AS      => ModalsView.TrySaveProjectAs(State),
                        _                            => false
                    };

                    if (handled || State.Modal is ModalDialogType.NEW_PROJECT or ModalDialogType.OPEN_PROJECT or ModalDialogType.SAVE_AS) {
                        RebuildUi();
                        _view.Invalidate();
                        _loopStrategy.SignalWakeup();

                        return;
                    }
                }

                _keyboardDispatcher.RootElement = _view.RootElement;

                if (_keyboardDispatcher.Dispatch(k)) {
                    RebuildUi();
                    _view.Invalidate();
                    _loopStrategy.SignalWakeup();

                    return;
                }
            }

            HandleKey(k);
            RebuildUi();
            _view.Invalidate();
            _loopStrategy.SignalWakeup();

            return;
        }

        NKDebug.Debug(k.ToString());

        // Top navbar accelerators / toggle
        if (k.Key == KeyCode.F10) {
            if (State.ActiveTopNavTab == TopNavTab.NONE)
                State.OpenTopNav(TopNavTab.FILE, true);
            else
                State.CloseTopNav();

            RebuildUi();
            _view.Invalidate();
            _loopStrategy.SignalWakeup();

            return;
        }

        if (k.Modifiers.GetHasAlt()) {
            TopNavTab? targetTab = k.Key switch {
                KeyCode.F => TopNavTab.FILE,
                KeyCode.E => TopNavTab.EDIT,
                KeyCode.V => TopNavTab.VIEW,
                KeyCode.H => TopNavTab.HELP,
                _         => null
            };

            if (targetTab.HasValue) {
                if (State.ActiveTopNavTab == targetTab.Value)
                    State.CloseTopNav();
                else
                    State.OpenTopNav(targetTab.Value, true);

                RebuildUi();
                _view.Invalidate();
                _loopStrategy.SignalWakeup();

                return;
            }
        }

        // If top navbar is open, route keys to navbar
        if (State.ActiveTopNavTab != TopNavTab.NONE) {
            HandleTopNavKey(k);
            RebuildUi();
            _view.Invalidate();
            _loopStrategy.SignalWakeup();

            return;
        }

        // Dismiss open dropdown overlays cleanly on Escape
        if (k.Key == KeyCode.ESCAPE && TryCloseOpenDropdown()) {
            RebuildUi();
            _view.Invalidate();
            _loopStrategy.SignalWakeup();

            return;
        }

        // Global keyboard shortcuts take precedence over focused inputs/trees/lists
        if (TryHandleGlobalShortcut(k)) {
            RebuildUi();
            _view.Invalidate();
            _loopStrategy.SignalWakeup();

            return;
        }

        // Pane switching (Ctrl+Tab, F6, Ctrl+Left/Right) in two-pane views
        if (State.ActiveTab is EditorTab.GLYPH_MAP or EditorTab.GLYPH_EDITOR) {
            var isCtrl = k.Modifiers.GetHasCtrl();

            if ((isCtrl && k.Key == KeyCode.TAB) || k.Key == KeyCode.F6) {
                TryCloseOpenDropdown();
                SwitchActivePane(null);
                RebuildUi();
                _view.Invalidate();
                _loopStrategy.SignalWakeup();

                return;
            }

            if (isCtrl && k.Key == KeyCode.ARROW_LEFT) {
                TryCloseOpenDropdown();
                SwitchActivePane(false);
                RebuildUi();
                _view.Invalidate();
                _loopStrategy.SignalWakeup();

                return;
            }

            if (isCtrl && k.Key == KeyCode.ARROW_RIGHT) {
                TryCloseOpenDropdown();
                SwitchActivePane(true);
                RebuildUi();
                _view.Invalidate();
                _loopStrategy.SignalWakeup();

                return;
            }
        }

        // Scoped Tab traversal (or pane switch when no field is active)
        if (k.Key == KeyCode.TAB && !k.Modifiers.GetHasCtrl()) {
            var dir = k.Modifiers.GetHasShift() ? FocusDirection.PREVIOUS : FocusDirection.NEXT;

            if (State.PreviewColorsDropdownOpen.Value && State.PreviewColorsDropdownMenu != null) {
                MoveFocusWithin(State.PreviewColorsDropdownMenu, dir);
                RebuildUi();
                _view.Invalidate();
                _loopStrategy.SignalWakeup();

                return;
            }

            if (State.ActiveTab is EditorTab.GLYPH_MAP or EditorTab.GLYPH_EDITOR && !HasOpenDropdown()) {
                if (_keyboardDispatcher.FocusedElement == null) {
                    SwitchActivePane(null, true);
                    RebuildUi();
                    _view.Invalidate();
                    _loopStrategy.SignalWakeup();

                    return;
                }

                var paneRoot = GetActivePaneRoot();

                if (paneRoot != null && MoveFocusWithin(paneRoot, dir)) {
                    RebuildUi();
                    _view.Invalidate();
                    _loopStrategy.SignalWakeup();

                    return;
                }
            }
        }

        _keyboardDispatcher.RootElement = _view.RootElement;

        if (_keyboardDispatcher.Dispatch(k)) {
            RebuildUi();
            _view.Invalidate();
            _loopStrategy.SignalWakeup();

            return;
        }

        HandleKey(k);
        RebuildUi();
        _view.Invalidate();
        _loopStrategy.SignalWakeup();
    }

    private static bool IsCtrlShortcut(KeyEventArgs k, KeyCode letter, char ctrlChar) =>
        !k.Modifiers.GetHasAlt() &&
        ((k.Key == letter && k.Modifiers.GetHasCtrl()) || k.Char == ctrlChar);

    private bool TryHandleGlobalShortcut(KeyEventArgs k) {
        if (IsCtrlShortcut(k, KeyCode.N, '\u000E')) {
            if (State.ActiveField != ActiveInputField.NONE)
                State.CommitFieldEditing();

            State.CloseDropdowns();
            HandleNewProject();

            return true;
        }

        if (IsCtrlShortcut(k, KeyCode.O, '\u000F')) {
            if (State.ActiveField != ActiveInputField.NONE)
                State.CommitFieldEditing();

            State.CloseDropdowns();
            HandleOpenProject();

            return true;
        }

        if (IsCtrlShortcut(k, KeyCode.S, '\u0013')) {
            if (State.ActiveField != ActiveInputField.NONE)
                State.CommitFieldEditing();

            State.CloseDropdowns();

            if (k.Modifiers.GetHasShift())
                HandleSaveAsProject();
            else
                SaveProject();

            return true;
        }

        if (IsCtrlShortcut(k, KeyCode.Q, '\u0011')) {
            if (State.ActiveField != ActiveInputField.NONE)
                State.CommitFieldEditing();

            State.CloseDropdowns();
            HandleExit();

            return true;
        }

        if (!k.Modifiers.GetHasAlt() && !k.Modifiers.GetHasCtrl())
            switch (k.Key) {
                case KeyCode.F1:
                    State.ActiveTab = EditorTab.CONFIG;

                    return true;
                case KeyCode.F2:
                    State.ActiveTab = EditorTab.GLYPH_MAP;

                    return true;
                case KeyCode.F3:
                    State.ActiveTab = EditorTab.GLYPH_EDITOR;

                    return true;
                case KeyCode.F4:
                    State.ActiveTab = EditorTab.PREVIEW;

                    return true;
                case KeyCode.F5:
                    State.CloseDropdowns();
                    CompileProject();

                    return true;
            }

        return false;
    }

    private static int GetTopNavItemCount(TopNavTab tab) =>
        tab switch {
            TopNavTab.FILE => 5,
            TopNavTab.EDIT => 3,
            TopNavTab.VIEW => 1,
            TopNavTab.HELP => 1,
            _              => 0
        };

    private void ExecuteTopNavItem(TopNavTab tab, int index) {
        switch (tab) {
            case TopNavTab.FILE: {
                switch (index) {
                    case 0: {
                        HandleNewProject();

                        break;
                    }
                    case 1: {
                        HandleOpenProject();

                        break;
                    }
                    case 2: {
                        SaveProject();

                        break;
                    }
                    case 3: {
                        HandleSaveAsProject();

                        break;
                    }
                    case 4: {
                        HandleExit();

                        break;
                    }
                }

                break;
            }

            case TopNavTab.EDIT: {
                switch (index) {
                    case 0: {
                        State.ActiveTab = EditorTab.CONFIG;

                        break;
                    }
                    case 1: {
                        State.ActiveTab = EditorTab.GLYPH_MAP;

                        break;
                    }
                    case 2: {
                        State.ActiveTab = EditorTab.GLYPH_EDITOR;

                        break;
                    }
                }

                break;
            }

            case TopNavTab.VIEW: {
                switch (index) {
                    case 0: {
                        State.ActiveTab = EditorTab.PREVIEW;

                        break;
                    }
                }

                break;
            }

            case TopNavTab.HELP: {
                switch (index) {
                    case 0: {
                        State.Modal = ModalDialogType.ABOUT;

                        break;
                    }
                }

                break;
            }
        }
    }

    private void HandleTopNavKey(KeyEventArgs k) {
        if (k.Key == KeyCode.ESCAPE) {
            State.CloseTopNav();

            return;
        }

        if (k.Key == KeyCode.ARROW_LEFT) {
            State.MoveTopNavTab(-1);

            return;
        }

        if (k.Key == KeyCode.ARROW_RIGHT) {
            State.MoveTopNavTab(1);

            return;
        }

        if (k.Key == KeyCode.ARROW_DOWN) {
            State.MoveTopNavHighlight(1, GetTopNavItemCount(State.ActiveTopNavTab));

            return;
        }

        if (k.Key == KeyCode.ARROW_UP) {
            State.MoveTopNavHighlight(-1, GetTopNavItemCount(State.ActiveTopNavTab));

            return;
        }

        if (k.Key == KeyCode.TAB) {
            var delta = k.Modifiers.GetHasShift() ? -1 : 1;
            State.MoveTopNavHighlight(delta, GetTopNavItemCount(State.ActiveTopNavTab));

            return;
        }

        if (k.Key == KeyCode.HOME) {
            State.TopNavHighlightedIndex = 0;

            return;
        }

        if (k.Key == KeyCode.END) {
            State.TopNavHighlightedIndex = Math.Max(0, GetTopNavItemCount(State.ActiveTopNavTab) - 1);

            return;
        }

        if (k.Key is KeyCode.ENTER or KeyCode.SPACE) {
            if (State.TopNavHighlightedIndex >= 0)
                ExecuteTopNavItem(State.ActiveTopNavTab, State.TopNavHighlightedIndex);

            State.CloseTopNav();

            return;
        }

        if (TryHandleGlobalShortcut(k)) {
            State.CloseTopNav();

            return;
        }

        // Submenu mnemonics
        var ch = char.ToUpperInvariant(k.Char);

        switch (State.ActiveTopNavTab) {
            case TopNavTab.FILE: {
                switch (ch) {
                    case 'N': {
                        ExecuteTopNavItem(TopNavTab.FILE, 0);
                        State.CloseTopNav();

                        return;
                    }
                    case 'O': {
                        ExecuteTopNavItem(TopNavTab.FILE, 1);
                        State.CloseTopNav();

                        return;
                    }
                    case 'S': {
                        ExecuteTopNavItem(TopNavTab.FILE, 2);
                        State.CloseTopNav();

                        return;
                    }
                    case 'A': {
                        ExecuteTopNavItem(TopNavTab.FILE, 3);
                        State.CloseTopNav();

                        return;
                    }
                    case 'X' or 'Q' or 'E': {
                        ExecuteTopNavItem(TopNavTab.FILE, 4);
                        State.CloseTopNav();

                        return;
                    }
                }

                break;
            }

            case TopNavTab.EDIT: {
                switch (ch) {
                    case 'C': {
                        ExecuteTopNavItem(TopNavTab.EDIT, 0);
                        State.CloseTopNav();

                        return;
                    }
                    case 'M': {
                        ExecuteTopNavItem(TopNavTab.EDIT, 1);
                        State.CloseTopNav();

                        return;
                    }
                    case 'G': {
                        ExecuteTopNavItem(TopNavTab.EDIT, 2);
                        State.CloseTopNav();

                        return;
                    }
                }

                break;
            }

            case TopNavTab.VIEW: {
                switch (ch) {
                    case 'P': {
                        ExecuteTopNavItem(TopNavTab.VIEW, 0);
                        State.CloseTopNav();

                        return;
                    }
                }

                break;
            }

            case TopNavTab.HELP: {
                switch (ch) {
                    case 'A': {
                        ExecuteTopNavItem(TopNavTab.HELP, 0);
                        State.CloseTopNav();

                        return;
                    }
                }

                break;
            }
        }
    }

    private void HandleKey(KeyEventArgs k) {
        // 1. If Modal dialog is active
        if (State.Modal != ModalDialogType.NONE) {
            if (k.Key == KeyCode.ESCAPE) {
                State.Modal = ModalDialogType.NONE;

                return;
            }

            if (State.ActiveField != ActiveInputField.NONE) {
                HandleActiveFieldKey(k);

                return;
            }

            if (State.Modal == ModalDialogType.CONFIRM_EXIT) {
                HandleConfirmExitKey(k);

                return;
            }

            if (State.Modal is ModalDialogType.MESSAGE or ModalDialogType.ABOUT && k.Key is KeyCode.ENTER or KeyCode.SPACE) {
                State.Modal = ModalDialogType.NONE;

                return;
            }

            if (State.Modal == ModalDialogType.ABOUT && k.Char is 'o' or 'O' or 'c' or 'C')
                State.Modal = ModalDialogType.NONE;

            return;
        }

        // 2. If an inline text input field is being edited
        if (State.ActiveField != ActiveInputField.NONE) {
            HandleActiveFieldKey(k);

            return;
        }

        // Quick numeric tabs: '1', '2', '3', '4' when nothing in particular holds focus (except canvas drawing)
        if (k.Modifiers                        == KeyModifiers.NONE &&
            _keyboardDispatcher.FocusedElement == null              &&
            !(State.ActiveTab == EditorTab.GLYPH_EDITOR && State.EditorCanvasPaneFocused)) {
            if (k.Char == '1') {
                _keyboardDispatcher.ClearFocus();
                State.ActiveTab = EditorTab.CONFIG;

                return;
            }

            if (k.Char == '2') {
                _keyboardDispatcher.ClearFocus();
                State.ActiveTab = EditorTab.GLYPH_MAP;

                return;
            }

            if (k.Char == '3') {
                _keyboardDispatcher.ClearFocus();
                State.ActiveTab = EditorTab.GLYPH_EDITOR;

                return;
            }

            if (k.Char == '4') {
                _keyboardDispatcher.ClearFocus();
                State.ActiveTab = EditorTab.PREVIEW;

                return;
            }
        }

        // 4. Tab-Specific Navigation & Interaction
        switch (State.ActiveTab) {
            case EditorTab.CONFIG: {
                HandleConfigTabKey(k);

                break;
            }
            case EditorTab.GLYPH_MAP: {
                HandleMapTabKey(k);

                break;
            }
            case EditorTab.GLYPH_EDITOR: {
                HandleCanvasTabKey(k);

                break;
            }
            case EditorTab.PREVIEW: {
                HandlePreviewTabKey(k);

                break;
            }
        }
    }

    private void HandleActiveFieldKey(KeyEventArgs k) {
        if (k.Key is KeyCode.ENTER or KeyCode.TAB) {
            State.CommitFieldEditing();

            return;
        }

        if (k.Key == KeyCode.ESCAPE) {
            State.CancelFieldEditing();

            return;
        }

        if (k.Key == KeyCode.BACKSPACE) {
            if (State.InputBuffer.Length > 0)
                State.InputBuffer = State.InputBuffer[..^1];

            return;
        }

        if (k.Key == KeyCode.DELETE) {
            State.InputBuffer = string.Empty;

            return;
        }

        if (k.Key == KeyCode.S && k.Modifiers.GetHasLeftCtrl()) {
            State.CancelFieldEditing();
            SaveProject();

            return;
        }

        if (!char.IsControl(k.Char) && k.Char != '\0')
            State.InputBuffer += k.Char;
    }

    private void HandleConfigTabKey(KeyEventArgs k) {
        if (k.Key == KeyCode.PAGE_DOWN) {
            State.ConfigScrollY.Value += 4;

            return;
        }

        if (k.Key == KeyCode.PAGE_UP) {
            State.ConfigScrollY.Value = Math.Max(0, State.ConfigScrollY.Value - 4);

            return;
        }

        if (k.Key == KeyCode.ARROW_UP) {
            _keyboardDispatcher.MoveFocus(FocusDirection.PREVIOUS);

            return;
        }

        if (k.Key == KeyCode.ARROW_DOWN) {
            _keyboardDispatcher.MoveFocus(FocusDirection.NEXT);

            return;
        }

        if (k.Key == KeyCode.ENTER && _keyboardDispatcher.FocusedElement == null)
            _keyboardDispatcher.SetFocus(State.ConfigNameInput);
    }

    private void HandleMapTabKey(KeyEventArgs k) {
        if (k.Key == KeyCode.ESCAPE) {
            if (_keyboardDispatcher.FocusedElement != null)
                _keyboardDispatcher.ClearFocus();

            return;
        }

        // In Right Pane (Glyph Config), Up/Down/Enter traverse form controls smoothly
        if (State.MapConfigPaneFocused && State.MapRightPaneRoot != null) {
            if (k.Key == KeyCode.ARROW_UP) {
                MoveFocusWithin(State.MapRightPaneRoot, FocusDirection.PREVIOUS);

                return;
            }

            if (k.Key == KeyCode.ARROW_DOWN || (k.Key == KeyCode.ENTER && _keyboardDispatcher.FocusedElement == null))
                MoveFocusWithin(State.MapRightPaneRoot, FocusDirection.NEXT);

            return;
        }

        var filtered    = State.GetFilteredGlyphs();
        var visibleRows = Math.Max(1, (State.ActiveGlyphListScrollViewer?.ViewportHeight ?? 15) - 1);

        if (k.Key == KeyCode.ARROW_UP) {
            if (filtered.Count > 0) {
                State.SelectedGlyphIndex = Math.Max(0, State.SelectedGlyphIndex - 1);
                EnsureSelectedGlyphInView(visibleRows);
            }

            return;
        }

        if (k.Key == KeyCode.ARROW_DOWN) {
            if (filtered.Count > 0) {
                State.SelectedGlyphIndex = Math.Min(filtered.Count - 1, State.SelectedGlyphIndex + 1);
                EnsureSelectedGlyphInView(visibleRows);
            }

            return;
        }

        if (k.Key == KeyCode.PAGE_UP) {
            if (filtered.Count > 0) {
                State.SelectedGlyphIndex  = Math.Max(0, State.SelectedGlyphIndex  - visibleRows);
                State.GlyphsScrollY.Value = Math.Max(0, State.GlyphsScrollY.Value - visibleRows);
            }

            return;
        }

        if (k.Key == KeyCode.PAGE_DOWN) {
            if (filtered.Count > 0) {
                State.SelectedGlyphIndex  = Math.Min(filtered.Count - 1,                        State.SelectedGlyphIndex  + visibleRows);
                State.GlyphsScrollY.Value = Math.Min(Math.Max(0, filtered.Count - visibleRows), State.GlyphsScrollY.Value + visibleRows);
            }

            return;
        }

        if (k.Key == KeyCode.HOME) {
            if (filtered.Count > 0) {
                State.SelectedGlyphIndex = 0;
                EnsureSelectedGlyphInView(visibleRows);
            }

            return;
        }

        if (k.Key == KeyCode.END) {
            if (filtered.Count > 0) {
                State.SelectedGlyphIndex = filtered.Count - 1;
                EnsureSelectedGlyphInView(visibleRows);
            }

            return;
        }

        if (k.Key == KeyCode.ENTER) {
            OpenSelectedGlyphFileInEditor();

            return;
        }

        if (k.Char is '+' or 'n' or 'N') {
            State.OpenNewGlyphModal();

            return;
        }

        if (k.Key == KeyCode.DELETE) {
            var selected = State.SelectedGlyph;

            if (selected == null)
                return;

            Project.Glyphs.Remove(selected);
            Project.IsDirty = true;
            State.SetStatus($"Deleted glyph '{selected.Symbol}'");

            var remaining = State.GetFilteredGlyphs().Count;

            if (State.SelectedGlyphIndex >= remaining)
                State.SelectedGlyphIndex = Math.Max(0, remaining - 1);

            State.SyncSelectedGlyphConfigInputs();

            return;
        }

        if (k.Char == '[') {
            if (State.SelectedGlyph is not { HasFile: true } g)
                return;

            g.Baseline--;
            g.IsModified    = true;
            Project.IsDirty = true;
            State.SyncSelectedGlyphConfigInputs();

            return;
        }

        if (k.Char == ']') {
            if (State.SelectedGlyph is not { HasFile: true } g)
                return;

            g.Baseline++;
            g.IsModified    = true;
            Project.IsDirty = true;
            State.SyncSelectedGlyphConfigInputs();
        }
    }

    private void HandleCanvasTabKey(KeyEventArgs k) {
        if (k.Key == KeyCode.ESCAPE) {
            if (_keyboardDispatcher.FocusedElement != null)
                _keyboardDispatcher.ClearFocus();

            return;
        }

        if (!State.EditorCanvasPaneFocused) {
            if (_keyboardDispatcher.FocusedElement != null) {
                if (State.EditorLeftPaneRoot != null) {
                    if (k.Key == KeyCode.ARROW_UP) {
                        MoveFocusWithin(State.EditorLeftPaneRoot, FocusDirection.PREVIOUS);

                        return;
                    }

                    if (k.Key == KeyCode.ARROW_DOWN)
                        MoveFocusWithin(State.EditorLeftPaneRoot, FocusDirection.NEXT);
                }
            }
            else if (k.Key == KeyCode.ENTER) {
                if (State.EditorLeftPaneRoot != null)
                    MoveFocusWithin(State.EditorLeftPaneRoot, FocusDirection.NEXT);
            }
            else if (k.Key is KeyCode.ARROW_UP or KeyCode.ARROW_DOWN or KeyCode.ARROW_LEFT or KeyCode.ARROW_RIGHT
                or KeyCode.SPACE or KeyCode.HOME or KeyCode.END or KeyCode.PAGE_UP or KeyCode.PAGE_DOWN) {
                State.FileTreeView.HandleKey(k);
            }

            return;
        }

        if (_keyboardDispatcher.FocusedElement == null) {
            if (State.EditorRightPaneRoot != null) {
                if (k.Key == KeyCode.ARROW_UP) {
                    MoveFocusWithin(State.EditorRightPaneRoot, FocusDirection.PREVIOUS);

                    return;
                }

                if (k.Key is KeyCode.ARROW_DOWN or KeyCode.ENTER)
                    MoveFocusWithin(State.EditorRightPaneRoot, FocusDirection.NEXT);
            }

            return;
        }

        var file = State.SelectedFile;

        if (file == null)
            return;

        var cur = State.CanvasCursor;

        if (k.Key == KeyCode.ARROW_UP) {
            State.CanvasCursor = new Point2D(cur.X, Math.Max(0, cur.Y - 1));

            return;
        }

        if (k.Key == KeyCode.ARROW_DOWN) {
            State.CanvasCursor = new Point2D(cur.X, Math.Min(Math.Max(0, file.Height - 1), cur.Y + 1));

            return;
        }

        if (k.Key == KeyCode.ARROW_LEFT) {
            State.CanvasCursor = new Point2D(Math.Max(0, cur.X - 1), cur.Y);

            return;
        }

        if (k.Key == KeyCode.ARROW_RIGHT) {
            State.CanvasCursor = new Point2D(Math.Min(Math.Max(0, file.Width - 1), cur.X + 1), cur.Y);

            return;
        }

        if (k.Key == KeyCode.ENTER) {
            State.CanvasCursor = new Point2D(0, Math.Min(Math.Max(0, file.Height - 1), cur.Y + 1));

            return;
        }

        if (k.Key == KeyCode.BACKSPACE) {
            var newX = Math.Max(0, cur.X - 1);
            file.SetCell(newX, cur.Y, ' ');
            Project.IsDirty    = true;
            State.CanvasCursor = new Point2D(newX, cur.Y);

            return;
        }

        if (k.Key == KeyCode.DELETE) {
            file.SetCell(cur.X, cur.Y, ' ');
            Project.IsDirty = true;

            return;
        }

        if (k.Key == KeyCode.SPACE || k.Char == ' ') {
            file.SetCell(cur.X, cur.Y, ' ');
            Project.IsDirty    = true;
            State.CanvasCursor = new Point2D(Math.Min(Math.Max(0, file.Width - 1), cur.X + 1), cur.Y);

            return;
        }

        if (k.Char == '[') {
            var primary = Project.GetLinkedGlyphs(file.RelativePath).FirstOrDefault(g => g.HasFile);

            if (primary != null) {
                primary.Baseline--;
                primary.IsModified = true;
                Project.IsDirty    = true;
                State.SyncSelectedFileSizeInputs();
            }

            return;
        }

        if (k.Char == ']') {
            var primary = Project.GetLinkedGlyphs(file.RelativePath).FirstOrDefault(g => g.HasFile);

            if (primary != null) {
                primary.Baseline++;
                primary.IsModified = true;
                Project.IsDirty    = true;
                State.SyncSelectedFileSizeInputs();
            }

            return;
        }

        // Printable drawing character
        if (!char.IsControl(k.Char) && k.Char != '\0') {
            file.SetCell(cur.X, cur.Y, k.Char);
            Project.IsDirty    = true;
            State.CanvasCursor = new Point2D(Math.Min(Math.Max(0, file.Width - 1), cur.X + 1), cur.Y);
        }
    }

    private void EnsureSelectedGlyphInView(int visibleRows) {
        if (visibleRows <= 0)
            return;

        var idx    = State.SelectedGlyphIndex;
        var scroll = State.GlyphsScrollY.Value;

        if (idx < scroll)
            State.GlyphsScrollY.Value = idx;
        else if (idx >= scroll + visibleRows)
            State.GlyphsScrollY.Value = idx - visibleRows + 1;
    }

    private void OpenSelectedGlyphFileInEditor() {
        if (State.SelectedGlyph is { HasFile: true } g && !string.IsNullOrWhiteSpace(g.FilePath)) {
            State.SelectFile(g.FilePath);
            State.ActiveTab = EditorTab.GLYPH_EDITOR;
        }
        else if (State.SelectedGlyph is { HasFile: false } nonFile) {
            State.SetStatus($"Glyph '{nonFile.Symbol}' ({nonFile.Type}) has no .nkg file.", true);
        }
        else {
            State.ActiveTab = EditorTab.GLYPH_EDITOR;
        }
    }

    private void InspectGlyphInMap(GlyphItem glyph) {
        var idx = State.GetFilteredGlyphs().IndexOf(glyph);

        if (idx < 0) {
            State.GlyphFilterText = string.Empty;
            State.CategoryFilter  = GlyphCategory.ALL;
            idx                   = State.GetFilteredGlyphs().IndexOf(glyph);
        }

        if (idx >= 0)
            State.SelectedGlyphIndex = idx;

        State.ActiveTab = EditorTab.GLYPH_MAP;
    }

    private void HandlePreviewTabKey(KeyEventArgs k) {
        if (k.Key == KeyCode.ENTER && _keyboardDispatcher.FocusedElement == null)
            _keyboardDispatcher.SetFocus(State.PreviewTextInput);
    }

    private bool HasOpenDropdown() =>
        State.CategoryDropdownOpen.Value     ||
        State.StylesDropdownOpen.Value       ||
        State.PreviewModeDropdownOpen.Value  ||
        State.PreviewAlignDropdownOpen.Value ||
        State.PreviewColorsDropdownOpen.Value;

    private bool TryCloseOpenDropdown() {
        if (!HasOpenDropdown())
            return false;

        IFocusableElement? returnTo = State.CategoryDropdownOpen.Value
            ? State.CategoryFilterButton
            : State.StylesDropdownOpen.Value
                ? State.GlyphStylesButton
                : State.PreviewModeDropdownOpen.Value
                    ? State.PreviewModeButton
                    : State.PreviewAlignDropdownOpen.Value
                        ? State.PreviewAlignButton
                        : State.PreviewColorsDropdownOpen.Value
                            ? State.PreviewColorsButton
                            : null;

        State.CloseDropdowns();

        if (returnTo != null)
            _keyboardDispatcher.SetFocus(returnTo);

        return true;
    }

    private IElement? GetActivePaneRoot() =>
        State.ActiveTab switch {
            EditorTab.GLYPH_MAP    => State.MapConfigPaneFocused ? State.MapRightPaneRoot : State.MapLeftPaneRoot,
            EditorTab.GLYPH_EDITOR => State.EditorCanvasPaneFocused ? State.EditorRightPaneRoot : State.EditorLeftPaneRoot,
            _                      => null
        };

    private static bool ContainsFocusable(IElement? root, IFocusableElement target) {
        if (root == null)
            return false;

        var list = new List<IFocusableElement>();
        FocusTreeWalker.CollectFocusables(root, list);

        for (var i = 0; i < list.Count; i++)
            if (ReferenceEquals(list[i], target))
                return true;

        return false;
    }

    private bool MoveFocusWithin(IElement containerRoot, FocusDirection direction) {
        var next = FocusTreeWalker.FindNext(
            containerRoot,
            _keyboardDispatcher.FocusedElement,
            direction,
            FocusNavigationMode.CYCLE
        );

        if (next == null)
            return false;

        _keyboardDispatcher.SetFocus(next);

        return true;
    }

    private void SwitchActivePane(bool? focusRight, bool preserveUnfocused = false) {
        if (State.ActiveTab == EditorTab.GLYPH_MAP) {
            var targetRight = focusRight ?? !State.MapConfigPaneFocused;
            var current     = _keyboardDispatcher.FocusedElement;

            if (current != null) {
                if (State.MapConfigPaneFocused)
                    State.LastMapRightFocus = current;
                else
                    State.LastMapLeftFocus = current;
            }

            State.MapConfigPaneFocused = targetRight;

            if (preserveUnfocused) {
                _keyboardDispatcher.ClearFocus();

                return;
            }

            if (targetRight) {
                var target = State.LastMapRightFocus != null && ContainsFocusable(State.MapRightPaneRoot, State.LastMapRightFocus)
                    ? State.LastMapRightFocus
                    : FocusTreeWalker.FindFirst(State.MapRightPaneRoot ?? _view.RootElement);

                if (target != null)
                    _keyboardDispatcher.SetFocus(target);
            }
            else {
                var target = State.LastMapLeftFocus != null && ContainsFocusable(State.MapLeftPaneRoot, State.LastMapLeftFocus)
                    ? State.LastMapLeftFocus
                    : State.MapListFocusHost;

                _keyboardDispatcher.SetFocus(target);
            }
        }
        else if (State.ActiveTab == EditorTab.GLYPH_EDITOR) {
            var targetRight = focusRight ?? !State.EditorCanvasPaneFocused;
            var current     = _keyboardDispatcher.FocusedElement;

            if (current != null) {
                if (State.EditorCanvasPaneFocused)
                    State.LastEditorRightFocus = current;
                else
                    State.LastEditorLeftFocus = current;
            }

            State.EditorCanvasPaneFocused = targetRight;

            if (preserveUnfocused) {
                _keyboardDispatcher.ClearFocus();

                return;
            }

            if (targetRight) {
                var target = State.LastEditorRightFocus != null && ContainsFocusable(State.EditorRightPaneRoot, State.LastEditorRightFocus)
                    ? State.LastEditorRightFocus
                    : State.EditorCanvasFocusHost;

                _keyboardDispatcher.SetFocus(target);
            }
            else {
                var target = State.LastEditorLeftFocus != null && ContainsFocusable(State.EditorLeftPaneRoot, State.LastEditorLeftFocus)
                    ? State.LastEditorLeftFocus
                    : State.FileTreeView;

                _keyboardDispatcher.SetFocus(target);
            }
        }
    }

    private void SaveProject() {
        try {
            Project.Save();
            State.SetStatus($"Saved font project '{Project.Name}' ({Project.Glyphs.Count} glyphs) successfully!");
        }
        catch (Exception ex) {
            State.SetStatus($"Error saving project: {ex.Message}", true);
        }
    }

    private void CompileProject() {
        try {
            var (outputPath, glyphCount, warnings) = Project.CompileDetailed();
            var warnNote = warnings.Count > 0 ? $" ({warnings.Count} warning(s))" : string.Empty;

            State.SetStatus($"Compiled successfully to '{Path.GetFileName(outputPath)}'!{warnNote}");
            State.Modal = ModalDialogType.MESSAGE;

            var sb = new StringBuilder();
            sb.AppendLine($"Font '{Project.Name}' compiled successfully!");
            sb.AppendLine($"Output: {outputPath}");
            sb.Append($"Glyphs: {glyphCount}");

            if (warnings.Count > 0) {
                sb.AppendLine();
                sb.AppendLine();
                sb.AppendLine($"Warnings ({warnings.Count}):");
                var shown = Math.Min(warnings.Count, 5);

                for (var i = 0; i < shown; i++)
                    sb.AppendLine($"! {warnings[i]}");

                if (warnings.Count > shown)
                    sb.Append($"... and {warnings.Count - shown} more warning(s).");
            }

            State.ModalMessage = sb.ToString();
        }
        catch (Exception ex) {
            var lines     = ex.Message.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
            var firstLine = lines.Length > 0 ? lines[0] : ex.Message;

            var statusSummary = lines.Length > 1
                ? $"{firstLine} (+{lines.Length - 1} more)"
                : firstLine;

            State.SetStatus($"Compile failed: {statusSummary}", true);
            State.Modal        = ModalDialogType.MESSAGE;
            State.ModalMessage = $"Failed to compile font:\n{ex.Message}";
        }
    }

    private void HandleConfirmExitKey(KeyEventArgs k) {
        if (k.Key is KeyCode.ARROW_LEFT or KeyCode.ARROW_UP) {
            State.ConfirmExitSelectedIndex = (State.ConfirmExitSelectedIndex + 2) % 3;

            return;
        }

        if (k.Key is KeyCode.ARROW_RIGHT or KeyCode.ARROW_DOWN) {
            State.ConfirmExitSelectedIndex = (State.ConfirmExitSelectedIndex + 1) % 3;

            return;
        }

        if (k.Key == KeyCode.TAB) {
            var delta = k.Modifiers.GetHasShift() ? 2 : 1;
            State.ConfirmExitSelectedIndex = (State.ConfirmExitSelectedIndex + delta) % 3;

            return;
        }

        if (k.Key == KeyCode.HOME) {
            State.ConfirmExitSelectedIndex = 0;

            return;
        }

        if (k.Key == KeyCode.END) {
            State.ConfirmExitSelectedIndex = 2;

            return;
        }

        if (k.Key is KeyCode.ENTER or KeyCode.SPACE) {
            switch (State.ConfirmExitSelectedIndex) {
                case 0: {
                    SaveAndExit();

                    break;
                }
                case 1: {
                    DiscardAndExit();

                    break;
                }
                case 2: {
                    State.Modal = ModalDialogType.NONE;

                    break;
                }
            }

            return;
        }

        var ch = char.ToUpperInvariant(k.Char);

        switch (ch) {
            case 'S' or 'Y': {
                SaveAndExit();

                break;
            }
            case 'D' or 'N': {
                DiscardAndExit();

                break;
            }
            case 'C': {
                State.Modal = ModalDialogType.NONE;

                break;
            }
        }
    }

    private void HandleNewProject() {
        if (Project.IsDirty) {
            State.PendingAfterConfirm      = PendingProjectAction.NEW_PROJECT;
            State.ConfirmExitSelectedIndex = 0;
            State.Modal                    = ModalDialogType.CONFIRM_EXIT;
        }
        else {
            State.OpenNewProjectModal();
        }
    }

    private void HandleOpenProject() {
        if (Project.IsDirty) {
            State.PendingAfterConfirm      = PendingProjectAction.OPEN_PROJECT;
            State.ConfirmExitSelectedIndex = 0;
            State.Modal                    = ModalDialogType.CONFIRM_EXIT;
        }
        else {
            State.OpenOpenProjectModal();
        }
    }

    private void HandleSaveAsProject() {
        State.OpenSaveAsModal();
    }

    private void HandleExit() {
        if (Project.IsDirty) {
            State.PendingAfterConfirm      = PendingProjectAction.EXIT;
            State.ConfirmExitSelectedIndex = 0;
            State.Modal                    = ModalDialogType.CONFIRM_EXIT;
        }
        else {
            _host.RequestClose();
        }
    }

    private void SaveAndExit() {
        SaveProject();
        ContinueAfterConfirm();
    }

    private void DiscardAndExit() {
        ContinueAfterConfirm();
    }

    private void ContinueAfterConfirm() {
        var next = State.PendingAfterConfirm;
        State.PendingAfterConfirm = PendingProjectAction.NONE;
        State.Modal               = ModalDialogType.NONE;

        switch (next) {
            case PendingProjectAction.NEW_PROJECT:  State.OpenNewProjectModal(); break;
            case PendingProjectAction.OPEN_PROJECT: State.OpenOpenProjectModal(); break;
            default:                                _host.RequestClose(); break;
        }
    }

    private IElement BuildUi() {
        var header = HeaderFooterView.BuildHeader(
            State,
            SaveProject,
            CompileProject,
            HandleExit,
            HandleNewProject,
            HandleOpenProject,
            HandleSaveAsProject
        );

        var body = State.ActiveTab switch {
            EditorTab.CONFIG       => ConfigView.Build(State),
            EditorTab.GLYPH_MAP    => GlyphMapView.Build(State, OpenSelectedGlyphFileInEditor),
            EditorTab.GLYPH_EDITOR => GlyphEditorView.Build(State, InspectGlyphInMap),
            EditorTab.PREVIEW      => PreviewView.Build(State),
            _                      => ConfigView.Build(State)
        };

        var footer = HeaderFooterView.BuildFooter(State);

        IElement mainContent = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 1,
            alignItems: FlexAlign.STRETCH,
            children: new[] {
                header,
                Flex.Item(body, 1, Dimension.Chars(0)),
                footer
            }
        );

        var root = new Border(
            mainContent,
            style: NKBorderStyle.GetBorderless(),
            padding: new Spacing(0, 0)
        );

        return new Popup(
            root,
            ModalsView.BuildModal(State, SaveAndExit, DiscardAndExit),
            State.Modal != ModalDialogType.NONE,
            isModal: true,
            dimBackground: true,
            closeOnClickOutside: false,
            onClose: () => State.Modal = ModalDialogType.NONE
        );
    }
}