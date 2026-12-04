// NeoKolors
// Copyright (c) 2026 KryKom

using NeoKolors.Common;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;

namespace NeoKolors.Tools.NKFont;

public static class HeaderFooterView {
    private static readonly NKColor ACCENT_COLOR     = NKColor.Magenta;
    private static readonly NKColor TOP_NAV_BCKG     = ACCENT_COLOR;
    private static readonly NKColor TOP_NAV_BCKG_ALT = NKColor.DarkMagenta;
    private static readonly NKColor TOP_NAV_TEXT     = NKColor.Black;
    private static readonly NKColor FOOTER_BCKG      = ACCENT_COLOR;

    private static readonly AnsiString.StyleMarker[] TOP_NAV_BUTTON_UNCLICKED = [
        new(
            0,
            new NKStyle(TOP_NAV_TEXT, NKColor.Inherit, NKTextStyles.UNDERLINE)
        ),
        new(
            1,
            new NKStyle(TOP_NAV_TEXT, NKColor.Inherit)
        )
    ];

    private static readonly NKStyle MENU_ITEM_NORMAL = new(NKColor.White, NKColor.Black);
    private static readonly NKStyle MENU_ITEM_HOVER  = new(NKColor.White, NKColor.FromRgb(30, 90, 160));

    private static Button CreateSubmenuButton(
        string      text,
        int         mnemonicIndex,
        Action      onClick,
        EditorState state,
        int         itemIndex
    ) {
        var ansiText = new AnsiString(text);

        return new Button(
            new Text(ansiText),
            _ => {
                state.CloseTopNav();
                onClick();
            },
            MENU_ITEM_NORMAL,
            MENU_ITEM_HOVER,
            focusStyle: MENU_ITEM_HOVER,
            borderStyle: NKBorderStyle.Borderless,
            onMouseEnter: _ => state.TopNavHighlightedIndex = itemIndex
        );
    }

    public static IElement BuildHeader(
        EditorState state,
        Action      onSave,
        Action      onCompile,
        Action      onExit,
        Action?     onNew    = null,
        Action?     onOpen   = null,
        Action?     onSaveAs = null
    ) {
        var p = state.Project;

        // --- file ---
        var isFileOpen = state.ActiveTopNavTab == TopNavTab.FILE;

        var fileBtn = new DropdownButton(
            new Border(
                new Text(
                    new AnsiString(
                        "File",
                        TOP_NAV_BUTTON_UNCLICKED
                    )
                ),
                new Spacing(0, 1),
                background: (Func<NKColor?>)(() => state.ActiveTopNavTab == TopNavTab.FILE
                    ? TOP_NAV_BCKG_ALT
                    : TOP_NAV_BCKG
                ),
                style: NKBorderStyle.GetBorderless()
            ),
            isFileOpen
        ) {
            BorderStyle = NKBorderStyle.GetBorderless(),
            Padding     = Spacing.Zero,
            ShowArrow   = false,
            IsFocusable = false,
            TabIndex    = -1,
            OnClick = (Action<ElementMouseEventArgs>)(args => {
                if (state.ActiveTopNavTab == TopNavTab.FILE)
                    state.CloseTopNav();
                else
                    state.OpenTopNav(TopNavTab.FILE, args.IsKeyboard);
            }),
            OnMouseEnter = (Action<ElementMouseEventArgs>)(_ => {
                if (state.ActiveTopNavTab != TopNavTab.NONE && state.ActiveTopNavTab != TopNavTab.FILE)
                    state.OpenTopNav(TopNavTab.FILE, false);
            })
        };

        var fileButtons = new IElement[] {
            CreateSubmenuButton("New              Ctrl+N", 0, onNew  ?? state.OpenNewProjectModal,  state, 0),
            CreateSubmenuButton("Open             Ctrl+O", 0, onOpen ?? state.OpenOpenProjectModal, state, 1),
            CreateSubmenuButton("Save             Ctrl+S", 0, onSave,                               state, 2),
            CreateSubmenuButton("Save as…   Ctrl+Shift+S", 5, onSaveAs ?? state.OpenSaveAsModal,    state, 3),
            CreateSubmenuButton("Exit             Ctrl+Q", 1, onExit,                               state, 4)
        };

        var fileGroup = new SelectionGroup(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 0,
                alignItems: FlexAlign.STRETCH,
                children: fileButtons
            ),
            fileButtons
        ) {
            Orientation      = SelectionOrientation.VERTICAL,
            WrapNavigation   = true,
            HighlightedIndex = isFileOpen ? state.TopNavHighlightedIndex : -1
        };

        var fileMenu = new Border(
            fileGroup,
            style: NKBorderStyle.GetNormal(NKStyle.Default with { BColor = NKColor.Black }),
            background: NKColor.Black
        );

        var file = new Dropdown(
            fileBtn,
            fileMenu,
            isFileOpen,
            (Action)(() => {
                if (state.ActiveTopNavTab == TopNavTab.FILE)
                    state.CloseTopNav();
            })
        );

        // --- edit ---
        var isEditOpen = state.ActiveTopNavTab == TopNavTab.EDIT;

        var editBtn = new DropdownButton(
            new Border(
                new Text(
                    new AnsiString(
                        "Edit",
                        TOP_NAV_BUTTON_UNCLICKED
                    )
                ),
                new Spacing(0, 1),
                background: (Func<NKColor?>)(() => state.ActiveTopNavTab == TopNavTab.EDIT
                    ? TOP_NAV_BCKG_ALT
                    : TOP_NAV_BCKG
                ),
                style: NKBorderStyle.GetBorderless()
            ),
            isEditOpen
        ) {
            BorderStyle = NKBorderStyle.GetBorderless(),
            Padding     = Spacing.Zero,
            ShowArrow   = false,
            IsFocusable = false,
            TabIndex    = -1,
            OnClick = (Action<ElementMouseEventArgs>)(args => {
                if (state.ActiveTopNavTab == TopNavTab.EDIT)
                    state.CloseTopNav();
                else
                    state.OpenTopNav(TopNavTab.EDIT, args.IsKeyboard);
            }),
            OnMouseEnter = (Action<ElementMouseEventArgs>)(_ => {
                if (state.ActiveTopNavTab != TopNavTab.NONE && state.ActiveTopNavTab != TopNavTab.EDIT)
                    state.OpenTopNav(TopNavTab.EDIT, false);
            })
        };

        var editButtons = new IElement[] {
            CreateSubmenuButton("Config   F1", 0, () => state.ActiveTab = EditorTab.CONFIG,       state, 0),
            CreateSubmenuButton("Map      F2", 0, () => state.ActiveTab = EditorTab.GLYPH_MAP,    state, 1),
            CreateSubmenuButton("Glyphs   F3", 0, () => state.ActiveTab = EditorTab.GLYPH_EDITOR, state, 2)
        };

        var editGroup = new SelectionGroup(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 0,
                alignItems: FlexAlign.STRETCH,
                children: editButtons
            ),
            editButtons
        ) {
            Orientation      = SelectionOrientation.VERTICAL,
            WrapNavigation   = true,
            HighlightedIndex = isEditOpen ? state.TopNavHighlightedIndex : -1
        };

        var editMenu = new Border(
            editGroup,
            style: NKBorderStyle.GetNormal(NKStyle.Default with { BColor = NKColor.Black }),
            background: NKColor.Black
        );

        var edit = new Dropdown(
            editBtn,
            editMenu,
            isEditOpen,
            (Action)(() => {
                if (state.ActiveTopNavTab == TopNavTab.EDIT)
                    state.CloseTopNav();
            })
        );

        // --- view ---
        var isViewOpen = state.ActiveTopNavTab == TopNavTab.VIEW;

        var viewBtn = new DropdownButton(
            new Border(
                new Text(
                    new AnsiString(
                        "View",
                        TOP_NAV_BUTTON_UNCLICKED
                    )
                ),
                new Spacing(0, 1),
                background: (Func<NKColor?>)(() => state.ActiveTopNavTab == TopNavTab.VIEW
                    ? TOP_NAV_BCKG_ALT
                    : TOP_NAV_BCKG
                ),
                style: NKBorderStyle.GetBorderless()
            ),
            isViewOpen
        ) {
            BorderStyle = NKBorderStyle.GetBorderless(),
            Padding     = Spacing.Zero,
            ShowArrow   = false,
            IsFocusable = false,
            TabIndex    = -1,
            OnClick = (Action<ElementMouseEventArgs>)(args => {
                if (state.ActiveTopNavTab == TopNavTab.VIEW)
                    state.CloseTopNav();
                else
                    state.OpenTopNav(TopNavTab.VIEW, args.IsKeyboard);
            }),
            OnMouseEnter = (Action<ElementMouseEventArgs>)(_ => {
                if (state.ActiveTopNavTab != TopNavTab.NONE && state.ActiveTopNavTab != TopNavTab.VIEW)
                    state.OpenTopNav(TopNavTab.VIEW, false);
            })
        };

        var viewButtons = new IElement[] {
            CreateSubmenuButton("Preview   F4", 0, () => state.ActiveTab = EditorTab.PREVIEW, state, 0)
        };

        var viewGroup = new SelectionGroup(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 0,
                alignItems: FlexAlign.STRETCH,
                children: viewButtons
            ),
            viewButtons
        ) {
            Orientation      = SelectionOrientation.VERTICAL,
            WrapNavigation   = true,
            HighlightedIndex = isViewOpen ? state.TopNavHighlightedIndex : -1
        };

        var viewMenu = new Border(
            viewGroup,
            style: NKBorderStyle.GetNormal(NKStyle.Default with { BColor = NKColor.Black }),
            background: NKColor.Black
        );

        var view = new Dropdown(
            viewBtn,
            viewMenu,
            isViewOpen,
            (Action)(() => {
                if (state.ActiveTopNavTab == TopNavTab.VIEW)
                    state.CloseTopNav();
            })
        );

        // --- help ---
        var isHelpOpen = state.ActiveTopNavTab == TopNavTab.HELP;

        var helpBtn = new DropdownButton(
            new Border(
                new Text(
                    new AnsiString(
                        "Help",
                        TOP_NAV_BUTTON_UNCLICKED
                    )
                ),
                new Spacing(0, 1),
                background: (Func<NKColor?>)(() => state.ActiveTopNavTab == TopNavTab.HELP
                    ? TOP_NAV_BCKG_ALT
                    : TOP_NAV_BCKG
                ),
                style: NKBorderStyle.GetBorderless()
            ),
            isHelpOpen
        ) {
            BorderStyle = NKBorderStyle.GetBorderless(),
            Padding     = Spacing.Zero,
            ShowArrow   = false,
            IsFocusable = false,
            TabIndex    = -1,
            OnClick = (Action<ElementMouseEventArgs>)(args => {
                if (state.ActiveTopNavTab == TopNavTab.HELP)
                    state.CloseTopNav();
                else
                    state.OpenTopNav(TopNavTab.HELP, args.IsKeyboard);
            }),
            OnMouseEnter = (Action<ElementMouseEventArgs>)(_ => {
                if (state.ActiveTopNavTab != TopNavTab.NONE && state.ActiveTopNavTab != TopNavTab.HELP)
                    state.OpenTopNav(TopNavTab.HELP, false);
            })
        };

        var helpButtons = new IElement[] {
            CreateSubmenuButton("About", 0, () => state.Modal = ModalDialogType.ABOUT, state, 0)
        };

        var helpGroup = new SelectionGroup(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 0,
                alignItems: FlexAlign.STRETCH,
                children: helpButtons
            ),
            helpButtons
        ) {
            Orientation      = SelectionOrientation.VERTICAL,
            WrapNavigation   = true,
            HighlightedIndex = isHelpOpen ? state.TopNavHighlightedIndex : -1
        };

        var helpMenu = new Border(
            helpGroup,
            style: NKBorderStyle.GetNormal(NKStyle.Default with { BColor = NKColor.Black }),
            background: NKColor.Black
        );

        var help = new Dropdown(
            helpBtn,
            helpMenu,
            isHelpOpen,
            (Action)(() => {
                if (state.ActiveTopNavTab == TopNavTab.HELP)
                    state.CloseTopNav();
            })
        );

        var topBar = new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            alignItems: FlexAlign.START,
            children: new IElement[] { file, edit, view, help },
            padding: Spacing.Zero,
            margin: Spacing.Zero
        );

        return new Border(
            topBar,
            style: NKBorderStyle.GetBorderless(),
            padding: new Spacing(0, 1),
            background: TOP_NAV_BCKG,
            sizing: new Sizing(Dimension.GrowTrack(), Dimension.Chars(1))
        );
    }

    public static IElement BuildFooter(EditorState state) {
        var projectName = new Text(
            new AnsiString(
                $"[project: {state.Project.Name}{(state.Project.IsDirty ? "*" : "")}]",
                new NKStyle(NKColor.Black, NKColor.Inherit)
            )
        );

        var statusText = new Text(
            new AnsiString($"[{GetStatusText(state.ActiveTab)}]", new NKStyle(NKColor.Black, NKColor.Inherit))
        );

        var bar = new Flex(
            direction: FlexDirection.ROW,
            alignItems: FlexAlign.START,
            gap: 3,
            children: new IElement[] { projectName, statusText }
        );

        return new Border(
            bar,
            style: NKBorderStyle.GetBorderless(),
            background: FOOTER_BCKG,
            padding: new Spacing(0, 2),
            sizing: new Sizing(Dimension.GrowTrack(), 1)
        );
    }

    private static string GetStatusText(EditorTab tab) {
        return tab switch {
            EditorTab.CONFIG       => "CONFIG",
            EditorTab.GLYPH_MAP    => "GLYPH MAP",
            EditorTab.GLYPH_EDITOR => "GLYPH EDITOR",
            EditorTab.PREVIEW      => "PREVIEW",
            _                      => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
        };
    }
}