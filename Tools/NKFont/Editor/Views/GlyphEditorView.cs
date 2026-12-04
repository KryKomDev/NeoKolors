// NeoKolors
// Copyright (c) 2026 KryKom

using Metriks;
using NeoKolors.Common;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;
using NeoKolors.Tui.Fonts.Xml.V3;

namespace NeoKolors.Tools.NKFont;

public static class GlyphEditorView {
    private static readonly NKStyle FOCUS_HIGHLIGHT =
        new(NKColor.Black, NKColor.Gray, NKTextStyles.BOLD);

    private static readonly NKStyle HOVER_STYLE =
        new(NKColor.White, NKColor.FromRgb(45, 45, 50));

    private static readonly NKStyle ALIGN_CELL_STYLE =
        new(NKColor.Black, NKColor.Cyan, NKTextStyles.BOLD);

    private static readonly NKStyle MASK_FORG_CELL_STYLE =
        new(NKColor.Green, NKColor.FromRgb(20, 45, 25), NKTextStyles.BOLD);

    private static readonly NKStyle MASK_BCKG_CELL_STYLE =
        new(NKColor.DarkYellow, NKColor.FromRgb(42, 36, 20));

    private static readonly ScrollBarTheme SCROLL_BAR_THEME = new() {
        TrackStyle = new NKStyle(NKColor.DarkGray),
        ThumbStyle = new NKStyle(NKColor.Gray)
    };

    public static IElement Build(EditorState state, Action<GlyphItem> onInspectGlyph) {
        var leftPane  = BuildFileTreePane(state);
        var rightPane = BuildEditorPane(state, onInspectGlyph);

        state.EditorLeftPaneRoot  = leftPane;
        state.EditorRightPaneRoot = rightPane;

        return new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            alignItems: FlexAlign.STRETCH,
            children: new IElement[] {
                Flex.Item(leftPane,  2, Dimension.Chars(0)),
                Flex.Item(rightPane, 5, Dimension.Chars(0))
            }
        );
    }

    private static IElement BuildFileTreePane(EditorState state) {
        var header = new Flex(
            direction: FlexDirection.ROW,
            justifyContent: JustifyContent.SPACE_BETWEEN,
            alignItems: FlexAlign.CENTER,
            children: new IElement[] {
                new Text(new AnsiString("PROJECT FILES", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD))),
                new Flex(
                    direction: FlexDirection.ROW,
                    gap: 1,
                    children: new IElement[] {
                        new Button(
                            (Text)"[New]",
                            _ => state.OpenNewFileModal(SuggestNewFileName(state)),
                            hoverStyle: HOVER_STYLE,
                            focusStyle: FOCUS_HIGHLIGHT,
                            borderStyle: NKBorderStyle.Borderless,
                            padding: Spacing.Zero
                        ),
                        new Button(
                            (Text)"[Refresh]",
                            _ => {
                                state.Project.ScanProjectFiles();
                                state.RefreshFileTree();
                                state.SetStatus($"Rescanned project files ({state.Project.Files.Count} total)");
                            },
                            hoverStyle: HOVER_STYLE,
                            focusStyle: FOCUS_HIGHLIGHT,
                            borderStyle: NKBorderStyle.Borderless,
                            padding: Spacing.Zero
                        )
                    }
                )
            }
        );

        var footer = new Text(
            new AnsiString(
                $"{state.Project.Files.Count} file(s) · Config files hidden",
                new NKStyle(NKColor.DarkGray)
            )
        );

        return new Border(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                alignItems: FlexAlign.STRETCH,
                children: new IElement[] {
                    header,
                    Flex.Item(state.FileTreeView, 1, Dimension.Chars(0)),
                    footer
                }
            ),
            style: NKBorderStyle.GetNormal(new NKStyle(!state.EditorCanvasPaneFocused ? NKColor.White : NKColor.DarkGray)),
            padding: new Spacing(0, 1)
        );
    }

    private static IElement BuildEditorPane(EditorState state, Action<GlyphItem> onInspectGlyph) {
        var rightBorderStyle = NKBorderStyle.GetNormal(
            new NKStyle(state.EditorCanvasPaneFocused ? NKColor.White : NKColor.DarkGray)
        );

        var file = state.SelectedFile;

        if (file == null)
            return new Border(
                new Text(
                    new AnsiString(
                        " No .nkg glyph files found in this project.\n Click '+File' on the left to create a new glyph file.",
                        new NKStyle(NKColor.DarkGray)
                    )
                ),
                style: rightBorderStyle,
                padding: new Spacing(1, 2)
            );

        // new structure:

        // Filename
        // 
        // linked glyphs:
        // - glyph a 
        // - glyph b
        // ...
        // + link glyph
        //
        // (editor)
        // Width: - 2   +    Height: - 2   +    Baseline: - 0   +    |  ALIGN POINTS 
        // [Trim] [Clear]                                            |  - '+' unused
        //                                                           |                              
        //     12                                                    |  MASKING
        // 0 | he                                                    |  - Space: literal
        // 1 | lo                                                    |  - Foreground: "<some chars>"
        //                                                           |  - Background: "<some chars>"


        var linkedGlyphs = state.Project.GetLinkedGlyphs(file.RelativePath);
        var primaryGlyph = linkedGlyphs.FirstOrDefault(g => g.HasFile);
        var rules        = ResolveRules(state, primaryGlyph);

        // Keep size and baseline inputs aligned when switching files, trimming, or using keyboard shortcuts
        var targetBase = primaryGlyph != null ? Math.Clamp(primaryGlyph.Baseline, -64, 64) : 0;

        if ((!state.EditorWidthInput.HasFocus    && state.EditorWidthInput.IntValue    != file.Width)  ||
            (!state.EditorHeightInput.HasFocus   && state.EditorHeightInput.IntValue   != file.Height) ||
            (!state.EditorBaselineInput.HasFocus && state.EditorBaselineInput.IntValue != targetBase)
        )
            state.SyncSelectedFileSizeInputs();

        // Clamp cursor to selected file bounds
        var curX = Math.Clamp(state.CanvasCursor.X, 0, Math.Max(0, file.Width  - 1));
        var curY = Math.Clamp(state.CanvasCursor.Y, 0, Math.Max(0, file.Height - 1));
        state.CanvasCursor = new Point2D(curX, curY);

        // 1. Top Filename
        var fileHeader = new Text(
            new AnsiString(
                $" EDITING \"{file.RelativePath}\"{(file.IsModified ? " *" : "")}",
                new AnsiString.StyleMarker(0, new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)),
                new AnsiString.StyleMarker(8, NKStyle.Default)
            )
        );

        // 2. Vertical Linked Glyphs List
        var linkedPanel = BuildLinkedGlyphsPanel(state, file, linkedGlyphs, onInspectGlyph);

        // 3. Editor Left Column: Dimensions/Baseline + Actions + Gapless Canvas Grid
        var metricRowCount   = primaryGlyph != null ? 3 : 2;
        var metricsTableRows = new List2D<IElement>(2, metricRowCount);
        metricsTableRows.Resize(2, metricRowCount);
        metricsTableRows[0, 0] = BuildFocusLabel("Width:", state.EditorWidthInput, state);
        metricsTableRows[1, 0] = state.EditorWidthInput;
        metricsTableRows[0, 1] = BuildFocusLabel("Height:", state.EditorHeightInput, state);
        metricsTableRows[1, 1] = state.EditorHeightInput;

        if (primaryGlyph != null) {
            metricsTableRows[0, 2] = BuildFocusLabel("Baseline:", state.EditorBaselineInput, state);
            metricsTableRows[1, 2] = state.EditorBaselineInput;
        }

        var metricsTable = new Table(
            metricsTableRows,
            style: NKTableStyle.Borderless,
            cellPadding: new Spacing(0, 0, 0, 1),
            margin: Spacing.Zero
        );

        var metricsBlock = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 0,
            alignItems: FlexAlign.START,
            margin: Spacing.Zero,
            padding: new Spacing(0, 1),
            children: new IElement[] {
                new Text(new AnsiString("METRICS", NKStyle.Default)),
                metricsTable
            }
        );

        var actionsBlock = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 0,
            alignItems: FlexAlign.START,
            margin: Spacing.Zero,
            padding: new Spacing(0, 1),
            children: new IElement[] {
                new Text(new AnsiString("EDITOR", NKStyle.Default)),
                new Flex(
                    direction: FlexDirection.ROW,
                    gap: 2,
                    alignItems: FlexAlign.START,
                    margin: Spacing.Zero,
                    padding: Spacing.Zero,
                    children: new IElement[] {
                        new Button(
                            new Text(new AnsiString("[Trim]")),
                            _ => {
                                file.Trim();
                                state.SyncSelectedFileSizeInputs();
                                MarkFileDirty(state);
                                state.SetStatus($"Trimmed '{file.RelativePath}' to {file.Width}x{file.Height}");
                            },
                            new NKStyle(NKColor.Gray),
                            HOVER_STYLE,
                            focusStyle: FOCUS_HIGHLIGHT,
                            borderStyle: NKBorderStyle.Borderless,
                            padding: Spacing.Zero
                        ),
                        new Button(
                            new Text(new AnsiString("[Clear]")),
                            _ => {
                                file.Clear();
                                MarkFileDirty(state);
                                state.SetStatus($"Cleared '{file.RelativePath}'");
                            },
                            new NKStyle(NKColor.Gray),
                            new NKStyle(NKColor.White, NKColor.DarkRed, NKTextStyles.BOLD),
                            focusStyle: FOCUS_HIGHLIGHT,
                            borderStyle: NKBorderStyle.Borderless,
                            padding: Spacing.Zero
                        )
                    }
                )
            }
        );

        // Contiguous Gapless Canvas Grid + Special Cell Highlighting
        var  gridLines = new List<IElement>();
        int? baselineY = primaryGlyph != null ? file.Height + primaryGlyph.Baseline - 1 : null;

        // Column coordinate header (5-char prefix matches " 0 │ " so digits sit flush over columns)
        List<AnsiChar> colHeaderChars = [
            .. "     ".Select(c => new AnsiChar(c, NKStyle.Default))
        ];

        for (var x = 0; x < file.Width; x++) {
            var colDigit    = (char)('0' + x % 10);
            var isCursorCol = x == state.CanvasCursor.X;

            var colStyle = isCursorCol
                ? new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)
                : new NKStyle(NKColor.DarkGray);

            colHeaderChars.Add(new AnsiChar(colDigit, colStyle));
        }

        gridLines.Add(new Text(new AnsiString(colHeaderChars)));

        for (var y = 0; y < file.Height; y++) {
            var rowY        = y;
            var isCursorRow = y == state.CanvasCursor.Y;
            var isBaseline  = y == baselineY;

            var rowChars = new List<AnsiChar>();

            var rowNumStr = $"{rowY,2} ";

            foreach (var ch in rowNumStr)
                rowChars.Add(new AnsiChar(ch, isCursorRow ? new NKStyle(NKColor.White, styles: NKTextStyles.BOLD) : new NKStyle(NKColor.DarkGray)));

            rowChars.Add(new AnsiChar('│', new NKStyle(isBaseline ? NKColor.White : NKColor.DarkGray, styles: NKTextStyles.BOLD)));
            rowChars.Add(new AnsiChar(' ', NKStyle.Default));

            for (var x = 0; x < file.Width; x++) {
                var c        = file.GetCell(x, y);
                var isCursor = x == state.CanvasCursor.X && y == state.CanvasCursor.Y;

                rowChars.Add(ClassifyCanvasCell(c, isCursor, rules));
            }

            if (isBaseline)
                foreach (var ch in $" ← Base ({primaryGlyph!.Symbol})")
                    rowChars.Add(new AnsiChar(ch, new NKStyle(NKColor.Gray)));

            var textElement = new Text(new AnsiString(rowChars));

            var rowRegion = new MouseRegion(
                textElement,
                e => {
                    state.EditorCanvasPaneFocused = true;
                    state.SetFocus(state.EditorCanvasFocusHost);
                    var cellX = Math.Clamp(e.LocalPosition.X - 5, 0, Math.Max(0, file.Width - 1));
                    state.CanvasCursor = new Point2D(cellX, rowY);
                    state.SetStatus($"Cursor at ({cellX}, {rowY})");
                }
            );

            gridLines.Add(rowRegion);
        }

        if (baselineY.HasValue) {
            if (baselineY.Value >= file.Height)
                gridLines.Add(new Text(new AnsiString($"  (Baseline is {baselineY.Value - file.Height + 1} row(s) below the grid)", new NKStyle(NKColor.DarkGray))));
            else if (baselineY.Value < 0)
                gridLines.Add(new Text(new AnsiString($"  (Baseline is {-baselineY.Value} row(s) above the grid)", new NKStyle(NKColor.DarkGray))));
        }

        var gridBlock = new Flex(direction: FlexDirection.COLUMN, gap: 0, children: gridLines.ToArray());
        state.EditorCanvasFocusHost.Child = gridBlock;

        var editorLeftColumn = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 1,
            alignItems: FlexAlign.STRETCH,
            children: new[] {
                linkedPanel,
                metricsBlock,
                actionsBlock,
                Flex.Item(state.EditorCanvasFocusHost, 1, Dimension.Chars(0))
            }
        );

        // 4. Right Inspector Column: Align Point Characters & Masking Characters
        var charPanel = BuildCharacterReferencePanel(file, primaryGlyph, rules);

        var workspaceRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            alignItems: FlexAlign.STRETCH,
            children: new[] {
                Flex.Item(editorLeftColumn, 1, Dimension.Chars(0)),
                Flex.Item(charPanel,        1, Dimension.Chars(0))
            }
        );

        var canvasModeTag = state.EditorCanvasFocusHost.HasFocus ? "Canvas" : "Controls";

        var hintText = new Text(
            new AnsiString(
                $"[{canvasModeTag}] Cursor: ({curX}, {curY}) | Click: Move cursor | Arrows/Type/Space/Del | Tab: Controls | Esc,Tab: Pane",
                new NKStyle(NKColor.DarkGray)
            )
        );

        return new Border(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                alignItems: FlexAlign.STRETCH,
                children: new IElement[] {
                    fileHeader,
                    Flex.Item(workspaceRow, 1, Dimension.Chars(0)),
                    hintText
                }
            ),
            style: rightBorderStyle,
            padding: new Spacing(0, 1)
        );
    }

    private sealed record GlyphEditorRules(
        char[]        AlignMarkers,
        HashSet<char> AlignMarkerSet,
        bool          MarkersAreOverride,
        XmlSpaceMask  SpaceConf,
        char[]        MaskForg,
        HashSet<char> MaskForgSet,
        char[]        MaskBckg,
        HashSet<char> MaskBckgSet,
        bool          MaskIsOverride
    );

    private static GlyphEditorRules ResolveRules(EditorState state, GlyphItem? primaryGlyph) {
        var markersAreOverride = !string.IsNullOrEmpty(primaryGlyph?.AlignPointMarkers);
        var rawMarkers         = markersAreOverride ? primaryGlyph!.AlignPointMarkers! : state.Project.AlignPointMarkers;
        var alignMarkers       = (rawMarkers ?? string.Empty).Distinct().ToArray();

        var maskIsOverride = !string.IsNullOrWhiteSpace(primaryGlyph?.Mask);
        var rawMask        = maskIsOverride ? primaryGlyph!.Mask : state.Project.Mask;

        var    spaceConf = XmlSpaceMask.SPACE_CHAR;
        char[] maskForg  = [];
        char[] maskBckg  = [];

        if (!string.IsNullOrWhiteSpace(rawMask) && XmlGlyphMask.TryParse(rawMask, out var parsedMask)) {
            spaceConf = parsedMask.Value.SpaceConf;
            maskForg  = parsedMask.Value.MapForg.Distinct().ToArray();
            maskBckg  = parsedMask.Value.MapBckg.Distinct().ToArray();
        }

        return new GlyphEditorRules(
            alignMarkers,
            [.. alignMarkers],
            markersAreOverride,
            spaceConf,
            maskForg,
            [.. maskForg],
            maskBckg,
            [.. maskBckg],
            maskIsOverride
        );
    }

    private static AnsiChar ClassifyCanvasCell(char c, bool isCursor, GlyphEditorRules rules) {
        if (isCursor)
            return new AnsiChar(c == ' ' ? '▌' : c, FOCUS_HIGHLIGHT);

        if (c != ' ' && rules.AlignMarkerSet.Contains(c))
            return new AnsiChar(c, ALIGN_CELL_STYLE);

        if (c == ' ') {
            var spaceStyle = rules.SpaceConf == XmlSpaceMask.FOREGROUND
                ? new NKStyle(NKColor.Green)
                : new NKStyle(NKColor.DarkGray);

            return new AnsiChar('·', spaceStyle);
        }

        if (rules.MaskBckgSet.Contains(c))
            return new AnsiChar(c, MASK_BCKG_CELL_STYLE);

        if (rules.MaskForgSet.Contains(c))
            return new AnsiChar(c, MASK_FORG_CELL_STYLE);

        return new AnsiChar(c, new NKStyle(NKColor.White, styles: NKTextStyles.BOLD));
    }

    private static IElement BuildCharacterReferencePanel(
        GlyphFileEntry   file,
        GlyphItem?       primaryGlyph,
        GlyphEditorRules rules
    ) {
        var charPositions = new Dictionary<char, List<Point2D>>();

        for (var y = 0; y < file.Height; y++)
        for (var x = 0; x < file.Width; x++) {
            var c = file.GetCell(x, y);

            if (!charPositions.TryGetValue(c, out var list)) {
                list             = [];
                charPositions[c] = list;
            }

            list.Add(new Point2D(x, y));
        }

        var alignPointItems = new List<IElement> {
            new Text(
                new AnsiString(
                    "ALIGN POINTS",
                    new NKStyle(NKColor.White)
                )
            )
        };

        if (rules.AlignMarkers.Length == 0)
            alignPointItems.Add(
                new Text(
                    new AnsiString(
                        "┊ (none)",
                        new AnsiString.StyleMarker(0, new NKStyle(NKColor.Gray)),
                        new AnsiString.StyleMarker(1, new NKStyle(NKColor.DarkGray))
                    )
                )
            );
        else
            foreach (var marker in rules.AlignMarkers) {
                var hasHits = charPositions.TryGetValue(marker, out var hits) && hits.Count > 0;

                var info = !hasHits
                    ? "unused"
                    : hits!.Count == 1
                        ? $"@ ({hits[0].X},{hits[0].Y})"
                        : $"{hits.Count}x (duplicate)";

                var infoStyle = !hasHits
                    ? new NKStyle(NKColor.DarkGray)
                    : hits!.Count == 1
                        ? new NKStyle(NKColor.White)
                        : new NKStyle(NKColor.Yellow);

                var rowChars = new List<AnsiChar> {
                    new('┊', new NKStyle(NKColor.Gray)),
                    new(' ', NKStyle.Default),
                    new('\'', new NKStyle(NKColor.DarkGray)),
                    new(marker, ALIGN_CELL_STYLE),
                    new('\'', new NKStyle(NKColor.DarkGray)),
                    new(' ', NKStyle.Default)
                };

                foreach (var ch in info)
                    rowChars.Add(new AnsiChar(ch, infoStyle));

                alignPointItems.Add(new Text(new AnsiString(rowChars)));
            }

        if (!string.IsNullOrWhiteSpace(primaryGlyph?.AlignPoints))
            alignPointItems.Add(new Text(new AnsiString($"┊ Explicit: {primaryGlyph.AlignPoints}", new NKStyle(NKColor.Gray))));

        var maskingItems = new List<IElement> {
            new Text(
                new AnsiString(
                    "MASKING",
                    new NKStyle(NKColor.White)
                )
            )
        };

        var spaceDesc = rules.SpaceConf switch {
            XmlSpaceMask.FOREGROUND => "foreground",
            XmlSpaceMask.SPACE_CHAR => "literal",
            _                       => "background"
        };

        maskingItems.Add(new Text(new AnsiString($"┊ Space: {spaceDesc}", new NKStyle(NKColor.Gray))));
        maskingItems.Add(BuildMaskInlineRow("Foreground", rules.MaskForg, MASK_FORG_CELL_STYLE));
        maskingItems.Add(BuildMaskInlineRow("Background", rules.MaskBckg, MASK_BCKG_CELL_STYLE));

        return new ScrollViewer(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                children: new[] {
                    new Flex(
                        direction: FlexDirection.COLUMN,
                        gap: 0,
                        children: alignPointItems
                    ),
                    new Flex(
                        direction: FlexDirection.COLUMN,
                        gap: 0,
                        children: maskingItems
                    )
                }
            ),
            ScrollBarVisibility.AUTO,
            ScrollBarVisibility.DISABLED,
            theme: SCROLL_BAR_THEME,
            sizing: new Sizing(Dimension.Chars(30), default)
        );
    }

    private static Text BuildMaskInlineRow(string label, char[] chars, NKStyle swatchStyle) {
        var rowChars = new List<AnsiChar>();
        var prefix   = $"┊ {label}: ";

        foreach (var ch in prefix)
            rowChars.Add(new AnsiChar(ch, new NKStyle(NKColor.Gray)));

        if (chars.Length == 0) {
            foreach (var ch in "(none)")
                rowChars.Add(new AnsiChar(ch, new NKStyle(NKColor.DarkGray)));
        }
        else {
            rowChars.Add(new AnsiChar('"', new NKStyle(NKColor.Gray)));

            foreach (var ch in chars) {
                var readable = FormatReadableChar(ch);

                foreach (var r in readable)
                    rowChars.Add(new AnsiChar(r, swatchStyle));
            }

            rowChars.Add(new AnsiChar('"', new NKStyle(NKColor.Gray)));
        }

        return new Text(new AnsiString(rowChars));
    }

    private static string FormatReadableChar(char c) =>
        c switch {
            ' '                      => "␣",
            '\t'                     => "\\t",
            _ when char.IsControl(c) => $"\\u{(int)c:X2}",
            _                        => c.ToString()
        };

    private static IElement BuildFocusLabel(string text, IFocusableElement field, EditorState state) {
        var style     = new NKStyle(field.HasFocus ? NKColor.White : NKColor.Gray);
        var labelText = new Text(new AnsiString(field.HasFocus ? $"> {text}" : $"┊ {text}", style));

        return new MouseRegion(
            labelText,
            _ => state.SetFocus(field)
        );
    }

    private static IElement BuildLinkedGlyphsPanel(
        EditorState       state,
        GlyphFileEntry    file,
        List<GlyphItem>   linkedGlyphs,
        Action<GlyphItem> onInspectGlyph
    ) {
        var items = new List<IElement> {
            new Text(new AnsiString($"LINKED GLYPHS ({linkedGlyphs.Count}):"))
        };

        if (linkedGlyphs.Count == 0)
            items.Add(
                new Text(
                    new AnsiString(
                        "┊ - (none)",
                        new AnsiString.StyleMarker(0, new NKStyle(NKColor.Gray)),
                        new AnsiString.StyleMarker(1, new NKStyle(NKColor.DarkGray))
                    )
                )
            );
        else
            foreach (var glyph in linkedGlyphs) {
                var target    = glyph;
                var chipLabel = FormatLinkedGlyphChip(target);

                items.Add(
                    new Button(
                        new Text(new AnsiString($"┊ {chipLabel}")),
                        _ => onInspectGlyph(target),
                        new NKStyle(NKColor.Gray),
                        HOVER_STYLE,
                        focusStyle: FOCUS_HIGHLIGHT,
                        borderStyle: NKBorderStyle.Borderless,
                        padding: Spacing.Zero
                    )
                );
            }

        items.Add(
            new Button(
                new Text(
                    new AnsiString(
                        "┊ [new]",
                        new AnsiString.StyleMarker(0, new NKStyle(NKColor.Gray)),
                        new AnsiString.StyleMarker(1, new NKStyle(NKColor.White))
                    )
                ),
                _ => state.OpenNewGlyphModal(file.RelativePath),
                new NKStyle(NKColor.White),
                HOVER_STYLE,
                focusStyle: FOCUS_HIGHLIGHT,
                borderStyle: NKBorderStyle.Borderless,
                padding: Spacing.Zero
            )
        );

        return new Flex(
            direction: FlexDirection.COLUMN,
            gap: 0,
            alignItems: FlexAlign.START,
            children: items.ToArray(),
            padding: new Spacing(0, 1)
        );
    }

    private static string FormatLinkedGlyphChip(GlyphItem g) {
        return g.Type switch {
            GlyphDefinitionType.UNDERLINE     => "[Underline]",
            GlyphDefinitionType.STRIKETHROUGH => "[Strikethrough]",
            GlyphDefinitionType.LIGATURE      => $"'{g.Symbol}' [Lig]",
            _                                 => $"'{g.Symbol}' [Comp]"
        };
    }

    private static void MarkFileDirty(EditorState state) {
        state.Project.IsDirty = true;
    }

    private static string SuggestNewFileName(EditorState state) {
        var dir = "";

        if (!string.IsNullOrEmpty(state.SelectedFilePath)) {
            var slash = state.SelectedFilePath.LastIndexOf('/');

            if (slash > 0)
                dir = state.SelectedFilePath[..(slash + 1)];
        }

        return $"{dir}new.nkg";
    }
}