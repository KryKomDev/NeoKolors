// NeoKolors
// Copyright (c) 2026 KryKom

using Metriks;
using NeoKolors.Common;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;

namespace NeoKolors.Tools.NKFont;

public static class ModalsView {
    private static readonly NKColor      MODAL_BG        = NKColor.FromRgb(28, 28, 32);
    private static readonly IBorderStyle MODAL_BORDER    = NKBorderStyle.GetNormal(new NKStyle(NKColor.Gray));
    private static readonly NKStyle      HIGHLIGHT_STYLE = new(NKColor.Black, NKColor.Gray, NKTextStyles.BOLD);
    private static readonly NKStyle      BUTTON_NORMAL   = new(NKColor.White, NKColor.Inherit);

    public static IElement? BuildModal(EditorState state, Action onSaveAndExit, Action onDiscardAndExit) {
        if (state.Modal == ModalDialogType.NONE)
            return null;

        return state.Modal switch {
            ModalDialogType.NEW_GLYPH    => BuildNewGlyphModal(state),
            ModalDialogType.NEW_FILE     => BuildNewFileModal(state),
            ModalDialogType.NEW_PROJECT  => BuildNewProjectModal(state),
            ModalDialogType.OPEN_PROJECT => BuildOpenProjectModal(state),
            ModalDialogType.SAVE_AS      => BuildSaveAsModal(state),
            ModalDialogType.CONFIRM_EXIT => BuildConfirmExitModal(state, onSaveAndExit, onDiscardAndExit),
            ModalDialogType.MESSAGE      => BuildMessageModal(state),
            ModalDialogType.ABOUT        => BuildAboutModal(state),
            _                            => null
        };
    }

    internal static bool TryCreateNewProject(EditorState state) {
        var path = state.ModalProjectPathInput.Text.AsT.Trim();
        var name = state.ModalProjectNameInput.Text.AsT.Trim();

        if (string.IsNullOrEmpty(path)) {
            state.ModalProjectError = "Folder path cannot be empty.";

            return false;
        }

        if (FontProject.LooksLikeProjectDirectory(path)) {
            state.ModalProjectError = "Target folder already contains a font project.";

            return false;
        }

        try {
            var created = FontProject.CreateNew(path, name);
            state.LoadProject(created);
            state.ModalProjectError = null;
            state.Modal             = ModalDialogType.NONE;
            state.SetFocus(null);
            state.SetStatus($"Created font '{created.Name}' at '{created.FontDirectory}'");

            return true;
        }
        catch (Exception ex) {
            state.ModalProjectError = $"Failed to create project: {ex.Message}";

            return false;
        }
    }

    internal static bool TryOpenProject(EditorState state) {
        var path = state.ModalProjectPathInput.Text.AsT.Trim();

        if (string.IsNullOrEmpty(path)) {
            state.ModalProjectError = "Folder path cannot be empty.";

            return false;
        }

        if (!FontProject.LooksLikeProjectDirectory(path)) {
            state.ModalProjectError = "Not a valid font folder (missing manifest.nkfont / Config.xml / Map.xml).";

            return false;
        }

        try {
            var loaded = FontProject.Load(path);
            state.LoadProject(loaded);
            state.ModalProjectError = null;
            state.Modal             = ModalDialogType.NONE;
            state.SetFocus(null);
            state.SetStatus($"Opened font '{loaded.Name}' ({loaded.Glyphs.Count} glyphs)");

            return true;
        }
        catch (Exception ex) {
            state.ModalProjectError = $"Failed to open project: {ex.Message}";

            return false;
        }
    }

    internal static bool TrySaveProjectAs(EditorState state) {
        var path = state.ModalProjectPathInput.Text.AsT.Trim();

        if (string.IsNullOrEmpty(path)) {
            state.ModalProjectError = "Destination folder path cannot be empty.";

            return false;
        }

        try {
            state.Project.SaveAs(path);
            state.RecordRecentProject(state.Project.FontDirectory);
            state.ModalProjectError = null;
            state.Modal             = ModalDialogType.NONE;
            state.SetFocus(null);
            state.SetStatus($"Saved project as '{state.Project.FontDirectory}'");

            return true;
        }
        catch (Exception ex) {
            state.ModalProjectError = $"Failed to save project: {ex.Message}";

            return false;
        }
    }

    private static IElement BuildNewProjectModal(EditorState state) {
        var formBody = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 0,
            alignItems: FlexAlign.STRETCH,
            children: new[] {
                BuildModalFormRow("Folder Path:", state.ModalProjectPathInput, state),
                BuildModalFormRow("Font Name:",   state.ModalProjectNameInput, state)
            }
        );

        var createBtn = new Button(
            new Text(new AnsiString("[ Create ]")),
            padding: Spacing.Zero,
            onClick: _ => TryCreateNewProject(state),
            normalStyle: BUTTON_NORMAL,
            hoverStyle: HIGHLIGHT_STYLE,
            focusStyle: HIGHLIGHT_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var cancelBtn = new Button(
            new Text(new AnsiString("[ Cancel ]")),
            padding: Spacing.Zero,
            onClick: _ => {
                state.Modal = ModalDialogType.NONE;
                state.SetFocus(null);
            },
            normalStyle: new NKStyle(NKColor.Gray, NKColor.Inherit),
            hoverStyle: HIGHLIGHT_STYLE,
            focusStyle: HIGHLIGHT_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var btnRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 2,
            justifyContent: JustifyContent.END,
            children: new IElement[] { cancelBtn, createBtn }
        );

        var bodyChildren = new List<IElement> { formBody };

        if (!string.IsNullOrEmpty(state.ModalProjectError))
            bodyChildren.Add(new Text(new AnsiString(state.ModalProjectError, new NKStyle(NKColor.Red))));

        bodyChildren.Add(Flex.Item(btnRow, alignSelf: FlexAlign.STRETCH));

        return new PopupWindow(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                alignItems: FlexAlign.STRETCH,
                children: bodyChildren.ToArray()
            ),
            new AnsiString("New Font Project", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)),
            background: MODAL_BG,
            borderStyle: MODAL_BORDER,
            padding: new Spacing(1, 2),
            showShadow: false,
            onClose: () => {
                state.Modal = ModalDialogType.NONE;
                state.SetFocus(null);
            },
            sizing: new Sizing(Dimension.Vw(80), default)
        );
    }

    private static IElement BuildOpenProjectModal(EditorState state) {
        var pathRow = BuildModalFormRow("Folder Path:", state.ModalProjectPathInput, state);

        var recentHeaderRow = new Flex(
            direction: FlexDirection.ROW,
            justifyContent: JustifyContent.SPACE_BETWEEN,
            alignItems: FlexAlign.CENTER,
            children: new IElement[] {
                new Text(new AnsiString("RECENT PROJECTS", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD))),
                new Button(
                    new Text(new AnsiString("[Clear Recent]")),
                    padding: Spacing.Zero,
                    onClick: _ => state.ClearRecentProjects(),
                    normalStyle: new NKStyle(NKColor.DarkGray, NKColor.Inherit),
                    hoverStyle: HIGHLIGHT_STYLE,
                    focusStyle: HIGHLIGHT_STYLE,
                    borderStyle: NKBorderStyle.Borderless
                )
            }
        );

        IElement recentBox = state.RecentProjects.Count > 0
            ? new Border(
                new ScrollViewer(
                    state.RecentProjectsList,
                    ScrollBarVisibility.AUTO,
                    ScrollBarVisibility.DISABLED
                ),
                style: NKBorderStyle.GetNormal(new NKStyle(NKColor.DarkGray)),
                padding: new Spacing(0, 1)
            )
            : new Text(new AnsiString(" (no recently opened projects)", new NKStyle(NKColor.DarkGray)));

        var openBtn = new Button(
            new Text(new AnsiString("[ Open ]")),
            padding: Spacing.Zero,
            onClick: _ => TryOpenProject(state),
            normalStyle: BUTTON_NORMAL,
            hoverStyle: HIGHLIGHT_STYLE,
            focusStyle: HIGHLIGHT_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var cancelBtn = new Button(
            new Text(new AnsiString("[ Cancel ]")),
            padding: Spacing.Zero,
            onClick: _ => {
                state.Modal = ModalDialogType.NONE;
                state.SetFocus(null);
            },
            normalStyle: new NKStyle(NKColor.Gray, NKColor.Inherit),
            hoverStyle: HIGHLIGHT_STYLE,
            focusStyle: HIGHLIGHT_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var btnRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 2,
            justifyContent: JustifyContent.END,
            children: new IElement[] { cancelBtn, openBtn }
        );

        var bodyChildren = new List<IElement> {
            pathRow,
            recentHeaderRow,
            Flex.Item(recentBox, 1, Dimension.Chars(0))
        };

        if (!string.IsNullOrEmpty(state.ModalProjectError))
            bodyChildren.Add(new Text(new AnsiString(state.ModalProjectError, new NKStyle(NKColor.Red))));

        bodyChildren.Add(Flex.Item(btnRow, alignSelf: FlexAlign.STRETCH));

        return new PopupWindow(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                alignItems: FlexAlign.STRETCH,
                children: bodyChildren.ToArray()
            ),
            new AnsiString("Open Font Project", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)),
            background: MODAL_BG,
            borderStyle: MODAL_BORDER,
            padding: new Spacing(1, 2),
            showShadow: false,
            onClose: () => {
                state.Modal = ModalDialogType.NONE;
                state.SetFocus(null);
            },
            sizing: new Sizing(Dimension.Vw(80), Dimension.Vh(80))
        );
    }

    private static IElement BuildSaveAsModal(EditorState state) {
        var pathRow = BuildModalFormRow("Target Folder:", state.ModalProjectPathInput, state);

        var saveBtn = new Button(
            new Text(new AnsiString("[ Save As ]")),
            padding: Spacing.Zero,
            onClick: _ => TrySaveProjectAs(state),
            normalStyle: BUTTON_NORMAL,
            hoverStyle: HIGHLIGHT_STYLE,
            focusStyle: HIGHLIGHT_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var cancelBtn = new Button(
            new Text(new AnsiString("[ Cancel ]")),
            padding: Spacing.Zero,
            onClick: _ => {
                state.Modal = ModalDialogType.NONE;
                state.SetFocus(null);
            },
            normalStyle: new NKStyle(NKColor.Gray, NKColor.Inherit),
            hoverStyle: HIGHLIGHT_STYLE,
            focusStyle: HIGHLIGHT_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var btnRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 2,
            justifyContent: JustifyContent.END,
            children: new IElement[] { cancelBtn, saveBtn }
        );

        var bodyChildren = new List<IElement> { pathRow };

        if (!string.IsNullOrEmpty(state.ModalProjectError))
            bodyChildren.Add(new Text(new AnsiString(state.ModalProjectError, new NKStyle(NKColor.Red))));

        bodyChildren.Add(Flex.Item(btnRow, alignSelf: FlexAlign.STRETCH));

        return new PopupWindow(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                alignItems: FlexAlign.STRETCH,
                children: bodyChildren.ToArray()
            ),
            new AnsiString("Save Project As", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)),
            background: MODAL_BG,
            borderStyle: MODAL_BORDER,
            padding: new Spacing(1, 2),
            showShadow: false,
            onClose: () => {
                state.Modal = ModalDialogType.NONE;
                state.SetFocus(null);
            },
            sizing: new Sizing(Dimension.Vw(80), default)
        );
    }

    private static IElement BuildNewGlyphModal(EditorState state) {
        var formMatrix = new List2D<IElement>(2, 3);
        formMatrix.Resize(2, 3);
        formMatrix[0, 0] = BuildModalLabel("Symbol:", state.ModalNewSymbolInput, state);
        formMatrix[1, 0] = state.ModalNewSymbolInput;
        formMatrix[0, 1] = BuildModalLabel("File:", state.ModalNewFileInput, state);
        formMatrix[1, 1] = state.ModalNewFileInput;
        formMatrix[0, 2] = BuildModalLabel("Type:", state.ModalNewTypeButton, state);
        formMatrix[1, 2] = state.ModalNewTypeButton;

        var formTable = new Table(formMatrix) {
            Style        = NKTableStyle.Borderless,
            ColumnWidths = new[] { Dimension.Chars(14), Dimension.Chars(34) },
            CellPadding  = new Spacing(0, 1)
        };

        var createBtn = new Button(
            new Text(new AnsiString("[ Create ]")),
            padding: Spacing.Zero,
            onClick: _ => {
                var symbol = state.ModalNewSymbolInput.Text.AsT.Trim();
                var file   = state.ModalNewFileInput.Text.AsT.Trim();

                if (string.IsNullOrEmpty(symbol)) {
                    state.SetStatus("Cannot create glyph: Symbol is empty.", true);

                    return;
                }

                if (string.IsNullOrEmpty(file))
                    file = SuggestFilePath(symbol);

                if (!file.EndsWith(".nkg", StringComparison.OrdinalIgnoreCase))
                    file += ".nkg";

                var isLig = state.ModalBool1 || symbol.Length > 1;

                var newGlyph = new GlyphItem {
                    Type     = isLig ? GlyphDefinitionType.LIGATURE : GlyphDefinitionType.COMPONENT,
                    Symbol   = symbol,
                    FilePath = FontProject.NormalizeRelativePath(file),
                    Baseline = 0,
                    Lines = [
                        "###",
                        "# #",
                        "###"
                    ],
                    IsModified = true
                };

                state.Project.BindGlyphToFile(newGlyph);
                state.Project.Glyphs.Add(newGlyph);
                state.Project.IsDirty = true;
                state.Modal           = ModalDialogType.NONE;
                state.SetFocus(null);

                state.SelectFile(newGlyph.FilePath);
                state.RefreshFileTree();
                state.SelectedGlyphIndex = state.GetFilteredGlyphs().IndexOf(newGlyph);
                state.SyncSelectedGlyphConfigInputs();
                state.ActiveTab = EditorTab.GLYPH_EDITOR;
                state.SetStatus($"Created new glyph '{symbol}' at '{newGlyph.FilePath}'");
            },
            normalStyle: BUTTON_NORMAL,
            hoverStyle: HIGHLIGHT_STYLE,
            focusStyle: HIGHLIGHT_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var cancelBtn = new Button(
            new Text(new AnsiString("[ Cancel ]")),
            padding: Spacing.Zero,
            onClick: _ => {
                state.Modal = ModalDialogType.NONE;
                state.SetFocus(null);
            },
            normalStyle: new NKStyle(NKColor.Gray, NKColor.Inherit),
            hoverStyle: HIGHLIGHT_STYLE,
            focusStyle: HIGHLIGHT_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var btnRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 2,
            justifyContent: JustifyContent.END,
            children: new IElement[] { cancelBtn, createBtn }
        );

        return new PopupWindow(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                alignItems: FlexAlign.STRETCH,
                children: new IElement[] { formTable, Flex.Item(btnRow, alignSelf: FlexAlign.STRETCH) }
            ),
            new AnsiString("Add New Glyph", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)),
            background: MODAL_BG,
            borderStyle: MODAL_BORDER,
            padding: new Spacing(1, 2),
            showShadow: false,
            onClose: () => {
                state.Modal = ModalDialogType.NONE;
                state.SetFocus(null);
            },
            sizing: new Sizing(Dimension.Chars(54), default)
        );
    }

    private static IElement BuildNewFileModal(EditorState state) {
        var formMatrix = new List2D<IElement>(2, 1);
        formMatrix.Resize(2, 1);
        formMatrix[0, 0] = BuildModalLabel("Path (.nkg):", state.ModalNewFileInput, state);
        formMatrix[1, 0] = state.ModalNewFileInput;

        var formTable = new Table(formMatrix) {
            Style        = NKTableStyle.Borderless,
            ColumnWidths = new[] { Dimension.Chars(14), Dimension.Chars(34) },
            CellPadding  = new Spacing(0, 1)
        };

        var createBtn = new Button(
            new Text(new AnsiString("[ Create ]")),
            padding: Spacing.Zero,
            onClick: _ => {
                var path = FontProject.NormalizeRelativePath(state.ModalNewFileInput.Text.AsT.Trim());

                if (string.IsNullOrEmpty(path)) {
                    state.SetStatus("Cannot create file: Path is empty.", true);

                    return;
                }

                if (!path.EndsWith(".nkg", StringComparison.OrdinalIgnoreCase))
                    path += ".nkg";

                var entry = state.Project.GetOrCreateFile(path, ["###", "# #", "###"]);
                entry.IsModified      = true;
                state.Project.IsDirty = true;
                state.Modal           = ModalDialogType.NONE;
                state.SetFocus(null);

                state.SelectFile(entry.RelativePath);
                state.RefreshFileTree();
                state.ActiveTab = EditorTab.GLYPH_EDITOR;
                state.SetStatus($"Created file '{entry.RelativePath}'");
            },
            normalStyle: BUTTON_NORMAL,
            hoverStyle: HIGHLIGHT_STYLE,
            focusStyle: HIGHLIGHT_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var cancelBtn = new Button(
            new Text(new AnsiString("[ Cancel ]")),
            padding: Spacing.Zero,
            onClick: _ => {
                state.Modal = ModalDialogType.NONE;
                state.SetFocus(null);
            },
            normalStyle: new NKStyle(NKColor.Gray, NKColor.Inherit),
            hoverStyle: HIGHLIGHT_STYLE,
            focusStyle: HIGHLIGHT_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var btnRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 2,
            justifyContent: JustifyContent.END,
            children: new IElement[] { cancelBtn, createBtn }
        );

        return new PopupWindow(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                alignItems: FlexAlign.STRETCH,
                children: new IElement[] { formTable, Flex.Item(btnRow, alignSelf: FlexAlign.STRETCH) }
            ),
            new AnsiString("New Glyph File", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)),
            background: MODAL_BG,
            borderStyle: MODAL_BORDER,
            padding: new Spacing(1, 2),
            showShadow: false,
            onClose: () => {
                state.Modal = ModalDialogType.NONE;
                state.SetFocus(null);
            },
            sizing: new Sizing(Dimension.Chars(54), default)
        );
    }

    private static IElement BuildModalFormRow(string label, IFocusableElement field, EditorState state, int labelWidth = 17) {
        var labelBox = new Border(
            BuildModalLabel(label, field, state),
            style: NKBorderStyle.GetBorderless(),
            padding: Spacing.Zero,
            sizing: new Sizing(Dimension.Chars(labelWidth), Dimension.Chars(1))
        );

        return new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            alignItems: FlexAlign.CENTER,
            children: new IElement[] {
                labelBox,
                Flex.Item(field, 1, Dimension.Chars(0))
            }
        );
    }

    private static IElement BuildModalLabel(string text, IFocusableElement field, EditorState state) {
        var labelText = new Text(new AnsiString(field.HasFocus ? $"> {text}" : $"┊ {text}", new NKStyle(NKColor.White)));

        return new MouseRegion(labelText, _ => state.SetFocus(field));
    }

    private static IElement BuildConfirmExitModal(EditorState state, Action onSaveAndExit, Action onDiscardAndExit) {
        var prompt = state.PendingAfterConfirm switch {
            PendingProjectAction.NEW_PROJECT  => "You have unsaved changes in this font project.\nDo you want to save before creating a new project?",
            PendingProjectAction.OPEN_PROJECT => "You have unsaved changes in this font project.\nDo you want to save before opening another project?",
            _                                 => "You have unsaved changes in this font project.\nDo you want to save before closing?"
        };

        var message = new Text(new AnsiString(prompt));

        var modalBg        = NKColor.DarkRed;
        var normalText     = NKColor.White;
        var normalStyle    = new NKStyle(normalText, NKColor.Inherit);
        var highlightStyle = new NKStyle(modalBg,    normalText);

        var mnemonicStyleBegin = NKStyle.Inherit with {
            Styles = NKTextStyles.UNDERLINE,
            InheritedStyles = ~NKTextStyles.UNDERLINE
        };

        var mnemonicStyleEnd = NKStyle.Inherit with {
            Styles = NKTextStyles.NONE,
            InheritedStyles = ~NKTextStyles.UNDERLINE
        };

        var saveText = new AnsiString(
            "[Save]",
            new AnsiString.StyleMarker(1, mnemonicStyleBegin),
            new AnsiString.StyleMarker(2, mnemonicStyleEnd)
        );

        var discardText = new AnsiString(
            "[Don't save]",
            new AnsiString.StyleMarker(1, mnemonicStyleBegin),
            new AnsiString.StyleMarker(2, mnemonicStyleEnd)
        );

        var cancelText = new AnsiString(
            "[Cancel]",
            new AnsiString.StyleMarker(1, mnemonicStyleBegin),
            new AnsiString.StyleMarker(2, mnemonicStyleEnd)
        );

        var saveBtn = new Button(
            new Text(saveText),
            padding: Spacing.Zero,
            onClick: _ => onSaveAndExit(),
            normalStyle: normalStyle,
            hoverStyle: highlightStyle,
            focusStyle: highlightStyle,
            borderStyle: NKBorderStyle.GetBorderless(),
            onMouseEnter: _ => state.ConfirmExitSelectedIndex = 0
        );

        var discardBtn = new Button(
            new Text(discardText),
            padding: Spacing.Zero,
            onClick: _ => onDiscardAndExit(),
            normalStyle: normalStyle,
            hoverStyle: highlightStyle,
            focusStyle: highlightStyle,
            borderStyle: NKBorderStyle.GetBorderless(),
            onMouseEnter: _ => state.ConfirmExitSelectedIndex = 1
        );

        var cancelBtn = new Button(
            new Text(cancelText),
            padding: Spacing.Zero,
            onClick: _ => state.Modal = ModalDialogType.NONE,
            normalStyle: normalStyle,
            hoverStyle: highlightStyle,
            focusStyle: highlightStyle,
            borderStyle: NKBorderStyle.GetBorderless(),
            onMouseEnter: _ => state.ConfirmExitSelectedIndex = 2
        );

        var btnRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 3,
            justifyContent: JustifyContent.CENTER,
            children: new IElement[] { saveBtn, discardBtn, cancelBtn }
        );

        var buttons = new SelectionGroup(btnRow, [saveBtn, discardBtn, cancelBtn]) {
            Orientation      = SelectionOrientation.HORIZONTAL,
            WrapNavigation   = true,
            HighlightedIndex = state.ConfirmExitSelectedIndex
        };

        return new PopupWindow(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                children: new IElement[] {
                    message,
                    Flex.Item(buttons, alignSelf: FlexAlign.STRETCH)
                }
            ),
            new AnsiString("Unsaved Changes"),
            background: NKColor.DarkRed,
            onClose: () => state.Modal = ModalDialogType.NONE,
            borderStyle: NKBorderStyle.GetNormal(new NKStyle(NKColor.White)),
            padding: new Spacing(1, 2),
            sizing: new Sizing(Dimension.Chars(52), default),
            showShadow: false
        );
    }

    private static IElement BuildMessageModal(EditorState state) {
        var rawLines     = (state.ModalMessage ?? string.Empty).Replace("\r\n", "\n").Split('\n');
        var longestLine  = rawLines.Length > 0 ? rawLines.Max(l => l.Length) : 0;
        var modalWidth   = Math.Clamp(longestLine + 8, 50, 78);
        var contentWidth = modalWidth - 6; // border (2) + horizontal padding (4)
        var wrappedLines = WrapMessageLines(rawLines, contentWidth, 16);

        var messageElements = new IElement[wrappedLines.Count];

        for (var i = 0; i < wrappedLines.Count; i++)
            messageElements[i] = new Text(
                new AnsiString(wrappedLines[i], new NKStyle(NKColor.White))
            );

        var messageBox = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 0,
            alignItems: wrappedLines.Count <= 1 ? FlexAlign.CENTER : FlexAlign.START,
            children: messageElements
        );

        var okBtn = new Button(
            new Text(new AnsiString("[ OK ]")),
            padding: Spacing.Zero,
            onClick: _ => state.Modal = ModalDialogType.NONE,
            normalStyle: BUTTON_NORMAL,
            hoverStyle: HIGHLIGHT_STYLE,
            focusStyle: HIGHLIGHT_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var btnRow = new Flex(
            direction: FlexDirection.ROW,
            justifyContent: JustifyContent.CENTER,
            children: new IElement[] { okBtn }
        );

        var buttons = new SelectionGroup(btnRow, [okBtn]) {
            HighlightedIndex = 0
        };

        return new PopupWindow(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                alignItems: FlexAlign.STRETCH,
                children: new IElement[] {
                    messageBox,
                    buttons
                }
            ),
            new AnsiString("Notification", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)),
            background: MODAL_BG,
            borderStyle: MODAL_BORDER,
            padding: new Spacing(1, 2),
            showShadow: false,
            onClose: () => state.Modal = ModalDialogType.NONE,
            sizing: new Sizing(Dimension.Chars(modalWidth), default)
        );
    }

    private static List<string> WrapMessageLines(string[] rawLines, int maxWidth, int maxLines) {
        var result = new List<string>(rawLines.Length);
        var width  = Math.Max(20, maxWidth);

        foreach (var raw in rawLines) {
            if (result.Count >= maxLines)
                break;

            if (raw.Length <= width) {
                result.Add(raw);

                continue;
            }

            var remaining = raw.AsSpan();

            while (remaining.Length > width && result.Count < maxLines) {
                var slice    = remaining[..width];
                var breakIdx = slice.LastIndexOf(' ');

                if (breakIdx <= 0)
                    breakIdx = width;

                result.Add(remaining[..breakIdx].ToString());
                remaining = remaining[breakIdx..].TrimStart();
            }

            if (remaining.Length > 0 && result.Count < maxLines)
                result.Add(remaining.ToString());
        }

        if (rawLines.Length > 0 && result.Count >= maxLines)
            result[^1] = result[^1].Length > width - 3 ? result[^1][..(width - 3)] + "..." : result[^1] + "...";

        return result;
    }

    private static IElement BuildAboutModal(EditorState state) {
        var version = typeof(ModalsView).Assembly.GetName().Version is { } v
            ? $"{v.Major}.{v.Minor}.{Math.Max(0, v.Build)}"
            : "0.1.0";

        var titleText = new Text(
            new AnsiString("NeoKolors Font Tool", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD))
        );

        var versionText = new Text(
            new AnsiString($"nkfont v{version}", new NKStyle(NKColor.Gray))
        );

        var header = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 0,
            alignItems: FlexAlign.CENTER,
            children: new IElement[] { titleText, versionText }
        );

        var descText = new Text(new AnsiString("Interactive terminal tool for NeoKolors fonts."));

        var repoLink = new Link(
            "https://github.com/KryKomDev/NeoKolors",
            "https://github.com/KryKomDev/NeoKolors",
            normalStyle: new NKStyle(NKColor.Gray, styles: NKTextStyles.UNDERLINE),
            hoverStyle: new NKStyle(NKColor.White, styles: NKTextStyles.BOLD | NKTextStyles.UNDERLINE)
        );

        var authorText = new Text(new AnsiString("Copyright (c) 2026 KryKom | MPL-2.0", new NKStyle(NKColor.DarkGray)));

        var details = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 0,
            alignItems: FlexAlign.CENTER,
            children: new IElement[] { descText, repoLink, authorText }
        );

        var okBtn = new Button(
            new Text(new AnsiString("[ OK ]")),
            padding: Spacing.Zero,
            onClick: _ => state.Modal = ModalDialogType.NONE,
            normalStyle: BUTTON_NORMAL,
            hoverStyle: HIGHLIGHT_STYLE,
            focusStyle: HIGHLIGHT_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var btnRow = new Flex(
            direction: FlexDirection.ROW,
            justifyContent: JustifyContent.CENTER,
            children: new IElement[] { okBtn }
        );

        var buttons = new SelectionGroup(btnRow, [okBtn]) {
            HighlightedIndex = 0
        };

        var content = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 1,
            alignItems: FlexAlign.CENTER,
            children: new IElement[] {
                header,
                details,
                Flex.Item(buttons, alignSelf: FlexAlign.STRETCH)
            }
        );

        return new PopupWindow(
            content,
            new AnsiString("About", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)),
            background: MODAL_BG,
            borderStyle: MODAL_BORDER,
            padding: new Spacing(1, 2),
            sizing: new Sizing(Dimension.Chars(56), default),
            onClose: () => state.Modal = ModalDialogType.NONE,
            showShadow: false
        );
    }

    internal static string SuggestFilePath(string symbol) {
        if (symbol.Length != 1)
            return $"ligatures/{symbol}.nkg";

        var c = symbol[0];

        if (char.IsLower(c))
            return $"lowercase/{c}.nkg";

        if (char.IsUpper(c))
            return $"uppercase/{c}.nkg";

        if (char.IsDigit(c))
            return $"digits/{c}.nkg";

        return $"special/{GetSpecialName(c)}.nkg";
    }

    private static string GetSpecialName(char c) {
        return c switch {
            '!'  => "exclamation",
            '"'  => "quote",
            '#'  => "hash",
            '$'  => "dollar",
            '%'  => "percent",
            '&'  => "ampersand",
            '\'' => "apostrophe",
            '('  => "lparen",
            ')'  => "rparen",
            '*'  => "asterisk",
            '+'  => "plus",
            ','  => "comma",
            '-'  => "dash",
            '.'  => "dot",
            '/'  => "slash",
            ':'  => "colon",
            ';'  => "semicolon",
            '<'  => "lt",
            '='  => "equal",
            '>'  => "gt",
            '?'  => "question",
            '@'  => "at",
            '['  => "lbracket",
            '\\' => "backslash",
            ']'  => "rbracket",
            '^'  => "caret",
            '_'  => "underscore",
            '`'  => "backtick",
            '{'  => "lbrace",
            '|'  => "pipe",
            '}'  => "rbrace",
            '~'  => "tilde",
            _    => $"char_{(int)c:X2}"
        };
    }
}