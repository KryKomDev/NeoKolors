// NeoKolors
// Copyright (c) 2026 KryKom

using Metriks;
using NeoKolors.Common;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;
using static NeoKolors.Tools.NKFont.GlyphDefinitionType;

namespace NeoKolors.Tools.NKFont;

public static class GlyphMapView {
    private static readonly NKStyle SELECTED_ROW_STYLE =
        new(NKColor.White, NKColor.DarkGray, NKTextStyles.BOLD);

    private static readonly NKStyle HOVER_ROW_STYLE =
        new(NKColor.White, NKColor.FromRgb(45, 45, 50));

    private static readonly NKStyle FOCUS_HIGHLIGHT =
        new(NKColor.Black, NKColor.Gray, NKTextStyles.BOLD);

    private static readonly ScrollBarTheme SCROLL_BAR_THEME = new() {
        TrackStyle = new NKStyle(NKColor.DarkGray),
        ThumbStyle = new NKStyle(NKColor.Gray)
    };

    public static IElement Build(EditorState state, Action onOpenCanvas) {
        var filtered = state.GetFilteredGlyphs();

        // 1. Filter (built-in TextInput) & Category Bars
        var clearFilterBtn = Button.FromText(
            " ✕ ",
            _ => {
                state.MapFilterInput.SetText(string.Empty);
                state.GlyphFilterText     = string.Empty;
                state.SelectedGlyphIndex  = 0;
                state.GlyphsScrollY.Value = 0;
            },
            new NKStyle(NKColor.DarkGray),
            new NKStyle(NKColor.White, styles: NKTextStyles.BOLD),
            focusStyle: FOCUS_HIGHLIGHT,
            borderStyle: NKBorderStyle.Borderless
        );

        var filterRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            alignItems: FlexAlign.CENTER,
            sizing: new Sizing(Dimension.GrowTrack(), Dimension.Chars(1)),
            children: new[] {
                BuildLabel("Search:", state.MapFilterInput, state),
                Flex.Item(state.MapFilterInput, 1, Dimension.Chars(0)),
                clearFilterBtn
            }
        );

        var categoryDropdown = new Dropdown(
            state.CategoryFilterButton,
            BuildDropdownMenuBox(state.CategoryFilterList),
            state.CategoryDropdownOpen
        );

        var categoryRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            alignItems: FlexAlign.CENTER,
            children: new[] {
                BuildLabel("Filter:", state.CategoryFilterButton, state),
                categoryDropdown
            }
        );

        // 2. Full Scrollable Glyph Table (borderless header + scrollable borderless data table)
        var totalFiltered = filtered.Count;

        var headerStyle = new NKStyle(NKColor.White, styles: NKTextStyles.BOLD);

        var headerCells = new IElement[] {
            new Text(new AnsiString("Symbol", headerStyle)),
            new Text(new AnsiString("Type",   headerStyle)),
            new Text(new AnsiString("Size",   headerStyle)),
            new Text(new AnsiString("Target", headerStyle))
        };

        var rowsData = new List2D<IElement>(4, totalFiltered);
        rowsData.Resize(4, totalFiltered);

        for (var i = 0; i < totalFiltered; i++) {
            var item       = filtered[i];
            var isSelected = i == state.SelectedGlyphIndex;

            var symStr  = FormatListSymbol(item);
            var typeStr = FormatListType(item);
            var sizeStr = FormatListSize(item);
            var target  = FormatListTarget(item);
            var modStr  = item.IsModified ? "*" : "";

            var rowStyle = isSelected
                ? SELECTED_ROW_STYLE
                : item.IsModified
                    ? new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)
                    : new NKStyle(NKColor.Gray);

            rowsData[0, i] = BuildGlyphTableCell($"{symStr}{modStr}", rowStyle, i, state);
            rowsData[1, i] = BuildGlyphTableCell(typeStr,             rowStyle, i, state);
            rowsData[2, i] = BuildGlyphTableCell(sizeStr,             rowStyle, i, state);
            rowsData[3, i] = BuildGlyphTableCell(target,              rowStyle, i, state);
        }

        var glyphsTable = new Table(rowsData) {
            Headers      = headerCells,
            Style        = NKTableStyle.Borderless,
            StickyHeader = true,
            CellPadding  = new Spacing(Dimension.Zero, Dimension.Chars(1))
        };

        IElement listContent = totalFiltered == 0
            ? new Flex(
                direction: FlexDirection.COLUMN,
                gap: 0,
                children: new IElement[] {
                    new Text(new AnsiString(" No glyphs matched filter.", new NKStyle(NKColor.DarkGray)))
                }
            )
            : glyphsTable;

        var listScroll = new ScrollViewer(
            listContent,
            scrollY: state.GlyphsScrollY,
            verticalScrollBarVisibility: ScrollBarVisibility.AUTO,
            horizontalScrollBarVisibility: ScrollBarVisibility.DISABLED,
            theme: SCROLL_BAR_THEME
        );

        state.ActiveGlyphListScrollViewer = listScroll;
        state.MapListFocusHost.Child      = listScroll;

        var selectedDisplay = totalFiltered == 0 ? 0 : Math.Clamp(state.SelectedGlyphIndex + 1, 1, totalFiltered);

        var paneHint = !state.MapConfigPaneFocused
            ? state.MapListFocusHost.HasFocus
                ? " [List · Esc,Tab: Config] "
                : " [Map · Esc,Tab: Config] "
            : " [Esc,Tab: Map] ";

        var countText = new Text(
            new AnsiString($" {selectedDisplay}/{totalFiltered} glyph(s){paneHint}", new NKStyle(NKColor.DarkGray))
        );

        var addBtn = Button.FromText(
            "[Add]",
            _ => state.OpenNewGlyphModal(),
            hoverStyle: FOCUS_HIGHLIGHT,
            focusStyle: FOCUS_HIGHLIGHT,
            borderStyle: NKBorderStyle.Borderless
        );

        var dupBtn = Button.FromText(
            "[Dup]",
            _ => DuplicateSelectedGlyph(state),
            hoverStyle: FOCUS_HIGHLIGHT,
            focusStyle: FOCUS_HIGHLIGHT,
            borderStyle: NKBorderStyle.Borderless
        );

        var delBtn = Button.FromText(
            "[Del]",
            _ => {
                var selected = state.SelectedGlyph;

                if (selected == null)
                    return;

                state.Project.Glyphs.Remove(selected);
                state.Project.IsDirty = true;
                state.SetStatus($"Deleted glyph '{selected.Symbol}'");

                var remaining = state.GetFilteredGlyphs().Count;

                if (state.SelectedGlyphIndex >= remaining)
                    state.SelectedGlyphIndex = Math.Max(0, remaining - 1);

                state.SyncSelectedGlyphConfigInputs();
            },
            hoverStyle: new NKStyle(NKColor.White, NKColor.DarkRed, NKTextStyles.BOLD),
            focusStyle: FOCUS_HIGHLIGHT,
            borderStyle: NKBorderStyle.Borderless
        );

        var editCanvasBtn = Button.FromText(
            "[Edit]",
            _ => onOpenCanvas(),
            new NKStyle(NKColor.White, styles: NKTextStyles.BOLD),
            FOCUS_HIGHLIGHT,
            focusStyle: FOCUS_HIGHLIGHT,
            borderStyle: NKBorderStyle.Borderless
        );

        var actionsBar = new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            children: new IElement[] { addBtn, dupBtn, delBtn, editCanvasBtn }
        );

        var footerRow = new Flex(
            direction: FlexDirection.ROW,
            justifyContent: JustifyContent.SPACE_BETWEEN,
            alignItems: FlexAlign.CENTER,
            children: new IElement[] { actionsBar, countText }
        );

        var leftPane = new Border(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                alignItems: FlexAlign.STRETCH,
                children: new IElement[] {
                    new Flex(
                        direction: FlexDirection.COLUMN,
                        gap: 0,
                        children: new IElement[] { filterRow, categoryRow }
                    ),
                    Flex.Item(state.MapListFocusHost, 1, Dimension.Chars(0)),
                    footerRow
                }
            ),
            style: NKBorderStyle.GetNormal(new NKStyle(!state.MapConfigPaneFocused ? NKColor.White : NKColor.DarkGray)),
            padding: new Spacing(0, 1)
        );

        // 3. Right Pane: Complete XML V3 Glyph Config Editor
        var rightPane = BuildGlyphConfigEditor(state, onOpenCanvas);

        state.MapLeftPaneRoot  = leftPane;
        state.MapRightPaneRoot = rightPane;

        return new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            alignItems: FlexAlign.STRETCH,
            children: new IElement[] {
                Flex.Item(leftPane,  2, Dimension.Chars(0)),
                Flex.Item(rightPane, 3, Dimension.Chars(0))
            }
        );
    }

    private static IElement BuildGlyphConfigEditor(EditorState state, Action onOpenCanvas) {
        var rightBorderStyle = NKBorderStyle.GetNormal(
            new NKStyle(state.MapConfigPaneFocused ? NKColor.White : NKColor.DarkGray)
        );

        var glyph = state.SelectedGlyph;
        state.GlyphConfigFieldScrollOffsets.Clear();

        if (glyph == null)
            return new Border(
                new Text(new AnsiString(" No glyph selected.\nSelect or add a glyph from the list.", new NKStyle(NKColor.DarkGray))),
                style: rightBorderStyle,
                padding: new Spacing(0, 1)
            );

        var cards   = new List<IElement>();
        var approxY = 0;

        void RegisterCard(string title, List<IElement[]> rows, params IFocusableElement[] fields) {
            foreach (var f in fields)
                state.GlyphConfigFieldScrollOffsets[f] = approxY;

            cards.Add(BuildConfigCard(title, rows));
            approxY += 1 + rows.Count + 1; // header + rows + gap
        }

        // 1. IDENTITY SECTION
        var identityRows = new List<IElement[]> {
            new[] { BuildLabel("Type", state.GlyphTypeButton, state), state.GlyphTypeButton }
        };

        if (glyph.Type is COMPONENT or LIGATURE or COMPOUND or AUTO_COMPOUND)
            identityRows.Add([BuildLabel("Symbol", state.GlyphSymbolInput, state), state.GlyphSymbolInput]);

        if (glyph.Type is COMPONENT or LIGATURE or COMPOUND)
            identityRows.Add([BuildLabel("Id", state.GlyphIdInput, state), state.GlyphIdInput]);

        if (glyph.Type is COMPONENT or LIGATURE or COMPOUND or AUTO_COMPOUND) {
            var stylesDropdown = new Dropdown(
                state.GlyphStylesButton,
                BuildDropdownMenuBox(state.GlyphStylesList),
                state.StylesDropdownOpen
            );

            identityRows.Add(
                [
                    BuildLabel("Styles", state.GlyphStylesButton, state),
                    stylesDropdown
                ]
            );
        }

        RegisterCard(
            "IDENTITY",
            identityRows,
            state.GlyphTypeButton,
            state.GlyphSymbolInput,
            state.GlyphIdInput,
            state.GlyphStylesButton
        );

        // 2. FILE & GEOMETRY SECTION (file-backed glyphs only)
        if (glyph.HasFile) {
            var openCanvasBtn = Button.FromText(
                " Open → ",
                _ => onOpenCanvas(),
                new NKStyle(NKColor.White, styles: NKTextStyles.BOLD),
                FOCUS_HIGHLIGHT,
                focusStyle: FOCUS_HIGHLIGHT,
                borderStyle: NKBorderStyle.Borderless
            );

            var fileEditorRow = new Flex(
                direction: FlexDirection.ROW,
                gap: 1,
                alignItems: FlexAlign.CENTER,
                children: new IElement[] {
                    Flex.Item(state.GlyphFileInput, 1),
                    openCanvasBtn
                }
            );

            var geomRows = new List<IElement[]> {
                new[] { BuildLabel("File",     state.GlyphFileInput,     state), fileEditorRow },
                new[] { BuildLabel("Baseline", state.GlyphBaselineInput, state), state.GlyphBaselineInput }
            };

            if (glyph.Type is UNDERLINE or STRIKETHROUGH)
                geomRows.Add(
                    [
                        BuildLabel("Above Letters", state.GlyphAboveLettersButton, state),
                        state.GlyphAboveLettersButton
                    ]
                );

            RegisterCard(
                "FILE & GEOMETRY",
                geomRows,
                state.GlyphFileInput,
                openCanvasBtn,
                state.GlyphBaselineInput,
                state.GlyphAboveLettersButton
            );

            // 3. MASK SECTION
            var maskRows = new List<IElement[]> {
                new[] { BuildLabel("Space Mode",  state.GlyphMaskSpaceButton,     state), state.GlyphMaskSpaceButton },
                new[] { BuildLabel("Custom Forg", state.GlyphMaskCustomForgInput, state), state.GlyphMaskCustomForgInput },
                new[] { BuildLabel("Custom Bckg", state.GlyphMaskCustomBckgInput, state), state.GlyphMaskCustomBckgInput }
            };

            RegisterCard(
                "MASK",
                maskRows,
                state.GlyphMaskSpaceButton,
                state.GlyphMaskCustomForgInput,
                state.GlyphMaskCustomBckgInput
            );
        }

        // 4. ALIGNMENT SECTION (all except UNDERLINE/STRIKETHROUGH)
        if (glyph.Type is COMPONENT
            or LIGATURE
            or COMPOUND
            or AUTO_COMPOUND
        ) {
            var alignRows = new List<IElement[]> {
                new[] { BuildLabel("Align Points", state.GlyphAlignPointsInput, state), state.GlyphAlignPointsInput }
            };

            if (glyph.Type is COMPONENT or LIGATURE) {
                alignRows.Add([BuildLabel("Point Markers",  state.GlyphAlignPointMarkersInput,  state), state.GlyphAlignPointMarkersInput]);
                alignRows.Add([BuildLabel("Replace Mode",   state.GlyphAlignReplaceModeButton,  state), state.GlyphAlignReplaceModeButton]);
                alignRows.Add([BuildLabel("Replace Custom", state.GlyphAlignReplaceCustomInput, state), state.GlyphAlignReplaceCustomInput]);
            }

            RegisterCard(
                "ALIGNMENT",
                alignRows,
                state.GlyphAlignPointsInput,
                state.GlyphAlignPointMarkersInput,
                state.GlyphAlignReplaceModeButton,
                state.GlyphAlignReplaceCustomInput
            );
        }

        // 5. COMPOUND SECTION
        if (glyph.Type == COMPOUND) {
            var compoundRows = new List<IElement[]> {
                new[] { BuildLabel("Main Glyph",  state.GlyphCompoundMainInput,      state), state.GlyphCompoundMainInput },
                new[] { BuildLabel("Secondary",   state.GlyphCompoundSecondaryInput, state), state.GlyphCompoundSecondaryInput },
                new[] { BuildLabel("Align Mode",  state.GlyphAlignDirectionButton,   state), state.GlyphAlignDirectionButton },
                new[] { BuildLabel("Custom Char", state.GlyphAlignCustomCharInput,   state), state.GlyphAlignCustomCharInput }
            };

            RegisterCard(
                "COMPOUND",
                compoundRows,
                state.GlyphCompoundMainInput,
                state.GlyphCompoundSecondaryInput,
                state.GlyphAlignDirectionButton,
                state.GlyphAlignCustomCharInput
            );
        }

        // 6. AUTO-COMPOUND SECTION
        if (glyph.Type == AUTO_COMPOUND) {
            var groupsGrid = BuildButtonGrid(state.GlyphApplicableGroupButtons.Values, 2);

            var autoRows = new List<IElement[]> {
                new[] { BuildLabel("Base Glyph",     state.GlyphAutoCompoundBaseInput,    state), state.GlyphAutoCompoundBaseInput },
                new[] { BuildLabel("Is Base Main",   state.GlyphIsBaseMainButton,         state), state.GlyphIsBaseMainButton },
                new[] { BuildLabel("Sec After Base", state.GlyphSecondaryAfterBaseButton, state), state.GlyphSecondaryAfterBaseButton },
                new[] { BuildLabel("Align Mode",     state.GlyphAlignDirectionButton,     state), state.GlyphAlignDirectionButton },
                new[] { BuildLabel("Custom Char",    state.GlyphAlignCustomCharInput,     state), state.GlyphAlignCustomCharInput },
                new[] { BuildMultiLabel("App. Groups", state.GlyphApplicableGroupButtons.Values, state), groupsGrid },
                new[] { BuildLabel("App. Chars", state.GlyphApplicableCharsInput, state), state.GlyphApplicableCharsInput }
            };

            List<IFocusableElement> autoFields = [
                state.GlyphAutoCompoundBaseInput,
                state.GlyphIsBaseMainButton,
                state.GlyphSecondaryAfterBaseButton,
                state.GlyphAlignDirectionButton,
                state.GlyphAlignCustomCharInput,
                .. state.GlyphApplicableGroupButtons.Values,
                state.GlyphApplicableCharsInput
            ];

            RegisterCard("AUTO-COMPOUND", autoRows, [.. autoFields]);
        }

        // 7. MINI ASCII PREVIEW (for file-backed glyphs)
        if (glyph.HasFile)
            cards.Add(BuildMiniPreviewCard(glyph));

        var content = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 1,
            children: cards.ToArray()
        );

        return new Border(
            new ScrollViewer(
                content,
                scrollY: state.GlyphConfigScrollY,
                theme: SCROLL_BAR_THEME
            ),
            style: rightBorderStyle,
            padding: new Spacing(0, 1)
        );
    }

    private static IElement BuildConfigCard(string title, List<IElement[]> rows) {
        var matrix = new List2D<IElement>(2, rows.Count);
        matrix.Resize(2, rows.Count);

        for (var r = 0; r < rows.Count; r++) {
            matrix[0, r] = rows[r][0];
            matrix[1, r] = rows[r][1];
        }

        var table = new Table(matrix) {
            Style        = NKTableStyle.Borderless,
            ColumnWidths = new[] { Dimension.Chars(18), Dimension.Auto },
            CellPadding  = new Spacing(0, 1)
        };

        var header = new Text(new AnsiString($" {title} ", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)));

        return new Flex(
            direction: FlexDirection.COLUMN,
            gap: 0,
            children: new IElement[] {
                header,

                // new Border(table, style: NKBorderStyle.GetNormal(), padding: new Spacing(0, 1))
                table
            }
        );
    }

    private static IElement BuildButtonGrid(IEnumerable<Button> buttons, int columns) {
        var rowList = new List<IElement>();
        var current = new List<IElement>();

        foreach (var btn in buttons) {
            current.Add(BuildFocusMarkedCheckbox(btn));

            if (current.Count == columns) {
                rowList.Add(new Flex(direction: FlexDirection.ROW, gap: 1, children: current.ToArray()));
                current.Clear();
            }
        }

        if (current.Count > 0)
            rowList.Add(new Flex(direction: FlexDirection.ROW, gap: 1, children: current.ToArray()));

        return new Flex(direction: FlexDirection.COLUMN, gap: 0, children: rowList.ToArray());
    }

    private static IElement BuildFocusMarkedCheckbox(Button btn) {
        if (!btn.HasFocus)
            return btn;

        return new Flex(
            direction: FlexDirection.ROW,
            gap: 0,
            children: new IElement[] {
                new Text(new AnsiString(">", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD))),
                btn
            }
        );
    }

    private static IElement BuildMiniPreviewCard(GlyphItem glyph) {
        var previewLines = new List<IElement>();
        var baselineY    = glyph.Height + glyph.Baseline - 1;
        var maxRows      = Math.Min(8, glyph.Height);

        for (var y = 0; y < maxRows; y++) {
            var lineChars = new List<AnsiChar>();
            var line      = y < glyph.Lines.Count ? glyph.Lines[y] : "";

            for (var x = 0; x < glyph.Width; x++) {
                var c = x < line.Length ? line[x] : ' ';

                if (c == ' ')
                    lineChars.Add(new AnsiChar('·', new NKStyle(NKColor.DarkGray)));
                else if (c is '+' or '*')
                    lineChars.Add(new AnsiChar(c, new NKStyle(NKColor.Cyan, styles: NKTextStyles.BOLD)));
                else
                    lineChars.Add(new AnsiChar(c, new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)));
            }

            if (y == baselineY) {
                lineChars.Add(new AnsiChar(' ', NKStyle.Default));

                foreach (var ch in "← Base")
                    lineChars.Add(new AnsiChar(ch, new NKStyle(NKColor.Gray)));
            }

            previewLines.Add(new Text(new AnsiString(lineChars)));
        }

        if (glyph.Height == 0)
            previewLines.Add(new Text(new AnsiString("(empty)", new NKStyle(NKColor.DarkGray))));

        var header = new Text(
            new AnsiString($" PREVIEW ({glyph.Width}x{glyph.Height}) ", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD))
        );

        return new Flex(
            direction: FlexDirection.COLUMN,
            gap: 0,
            children: new IElement[] {
                header,
                new Border(
                    new Flex(direction: FlexDirection.COLUMN, gap: 0, children: previewLines.ToArray()),
                    style: NKBorderStyle.GetNormal(),
                    padding: new Spacing(0, 1),
                    margin: new Spacing(0,  1)
                )
            }
        );
    }

    private static IElement BuildLabel(string text, IFocusableElement field, EditorState state) {
        var style     = new NKStyle(field.HasFocus ? NKColor.White : NKColor.Gray);
        var labelText = new Text(new AnsiString(field.HasFocus ? $"> {text}" : $"┊ {text}", style));

        return new MouseRegion(
            labelText,
            _ => state.SetFocus(field)
        );
    }

    private static IElement BuildMultiLabel(string text, IReadOnlyCollection<Button> fields, EditorState state) {
        var isFocused = fields.Any(f => f.HasFocus);
        var style     = new NKStyle(isFocused ? NKColor.White : NKColor.Gray);
        var labelText = new Text(new AnsiString(isFocused ? $"> {text}" : $"┊ {text}", style));

        return new MouseRegion(
            labelText,
            _ => {
                var first = fields.FirstOrDefault();

                if (first != null)
                    state.SetFocus(first);
            }
        );
    }

    private static void DuplicateSelectedGlyph(EditorState state) {
        var src = state.SelectedGlyph;

        if (src == null)
            return;

        var copy = new GlyphItem {
            Type               = src.Type,
            Symbol             = src.Type is COMPONENT or LIGATURE ? $"{src.Symbol}_copy" : src.Symbol,
            Id                 = string.IsNullOrEmpty(src.Id) ? null : $"{src.Id}_copy",
            FilePath           = src.FilePath,
            Baseline           = src.Baseline,
            Styles             = src.Styles,
            Mask               = src.Mask,
            AlignPoints        = src.AlignPoints,
            AlignPointMarkers  = src.AlignPointMarkers,
            AlignPointReplace  = src.AlignPointReplace,
            Main               = src.Main,
            Secondary          = src.Secondary,
            Align              = src.Align,
            Base               = src.Base,
            IsBaseMain         = src.IsBaseMain,
            SecondaryAfterBase = src.SecondaryAfterBase,
            ApplicableGroups   = src.ApplicableGroups,
            ApplicableChars    = src.ApplicableChars,
            AboveLetters       = src.AboveLetters,
            IsModified         = true
        };

        if (copy.HasFile)
            state.Project.BindGlyphToFile(copy);

        state.Project.Glyphs.Add(copy);
        state.Project.IsDirty    = true;
        state.SelectedGlyphIndex = state.GetFilteredGlyphs().IndexOf(copy);
        state.SetStatus($"Duplicated '{src.Symbol}'");
    }

    private static string FormatListSymbol(GlyphItem item) =>
        item.Type switch {
            UNDERLINE                      => "[Under]",
            STRIKETHROUGH                  => "[Strike]",
            _ when item.Symbol.Length == 1 => $"'{item.Symbol}'",
            _                              => $"\"{item.Symbol}\""
        };

    private static string FormatListType(GlyphItem item) =>
        item.Type switch {
            COMPONENT     => "Component",
            LIGATURE      => "Ligature",
            COMPOUND      => "Compound",
            AUTO_COMPOUND => "Auto-Coumpound",
            UNDERLINE     => "Effect (u)",
            STRIKETHROUGH => "Effect (s)",
            _             => "-"
        };

    private static string FormatListSize(GlyphItem item) =>
        item.Type switch {
            COMPOUND      => "-",
            AUTO_COMPOUND => "-",
            _             => $"{item.Width}x{item.Height}"
        };

    private static string FormatListTarget(GlyphItem item) =>
        item.Type switch {
            COMPOUND      => $"{item.Main}+{item.Secondary}",
            AUTO_COMPOUND => $"base:{item.Base}",
            _             => $"{item.FilePath}"
        };

    private static Button BuildGlyphTableCell(
        string      text,
        NKStyle     rowStyle,
        int         itemIndex,
        EditorState state
    ) {
        return new Button(
            new Text(new AnsiString(text, rowStyle)),
            padding: Spacing.Zero,
            onClick: _ => {
                state.SelectedGlyphIndex   = itemIndex;
                state.MapConfigPaneFocused = false;
                state.SetFocus(state.MapListFocusHost);
            },
            normalStyle: rowStyle,
            hoverStyle: HOVER_ROW_STYLE,
            focusStyle: SELECTED_ROW_STYLE,
            borderStyle: NKBorderStyle.Borderless
        ) {
            IsFocusable = false,
            TabIndex    = -1
        };
    }

    private static IElement BuildDropdownMenuBox(IElement menuContent) =>
        new Border(
            menuContent,
            style: NKBorderStyle.GetNormal(new NKStyle(NKColor.Gray, NKColor.Black)),
            background: NKColor.Black,
            padding: new Spacing(0, 1)
        );
}