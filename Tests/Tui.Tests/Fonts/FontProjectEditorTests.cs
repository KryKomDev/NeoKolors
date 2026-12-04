// NeoKolors
// Copyright (c) 2026 KryKom

using NeoKolors.Tools.NKFont;
using NeoKolors.Tui.Elements;

namespace NeoKolors.Tui.Fonts.Tests;

public sealed class FontProjectEditorTests : IDisposable {
    private readonly string _tempDir;

    public FontProjectEditorTests() {
        _tempDir = Path.Combine(Path.GetTempPath(), $"nkfont_proj_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose() {
        try {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, true);
        }
        catch {
            // Best-effort cleanup
        }
    }

    [Fact]
    public void ScanProjectFiles_ExcludesConfigFiles_AndBuildsHierarchicalTree() {
        Directory.CreateDirectory(Path.Combine(_tempDir, "upper"));
        Directory.CreateDirectory(Path.Combine(_tempDir, "lower"));
        Directory.CreateDirectory(Path.Combine(_tempDir, ".git"));
        Directory.CreateDirectory(Path.Combine(_tempDir, "logs"));

        File.WriteAllText(Path.Combine(_tempDir, "manifest.nkfont"),  "<FontManifest><Config>Config.xml</Config><Map>Map.xml</Map></FontManifest>");
        File.WriteAllText(Path.Combine(_tempDir, "Config.xml"),       "<FontConfig xmlns=\"https://neokolors.krykom.dev/schemas/NKFont/v3/FontConfig\"><Name>Test</Name></FontConfig>");
        File.WriteAllText(Path.Combine(_tempDir, "Map.xml"),          "<FontMap xmlns=\"https://neokolors.krykom.dev/schemas/NKFont/v3/FontMap\"/>");
        File.WriteAllText(Path.Combine(_tempDir, "out.nkf"),          "binary");
        File.WriteAllText(Path.Combine(_tempDir, ".git",  "HEAD"),    "ref: refs/heads/main");
        File.WriteAllText(Path.Combine(_tempDir, "logs",  "app.log"), "trace");
        File.WriteAllText(Path.Combine(_tempDir, "upper", "A.nkg"),   "# #\n###\n# #");
        File.WriteAllText(Path.Combine(_tempDir, "lower", "a.nkg"),   "###\n# #\n###");
        File.WriteAllText(Path.Combine(_tempDir, "accent.nkg"),       " ^ ");

        var project = FontProject.Load(_tempDir);

        Assert.Equal(3, project.Files.Count);
        Assert.Contains("upper/A.nkg", project.Files.Keys);
        Assert.Contains("lower/a.nkg", project.Files.Keys);
        Assert.Contains("accent.nkg",  project.Files.Keys);
        Assert.DoesNotContain("Config.xml", project.Files.Keys);
        Assert.DoesNotContain("Map.xml",    project.Files.Keys);
        Assert.DoesNotContain("out.nkf",    project.Files.Keys);

        var roots = project.BuildFileTreeNodes();
        Assert.Equal(3, roots.Count); // lower/, upper/, accent.nkg
        Assert.True(roots[0].IsBranch);
        Assert.Equal("lower", roots[0].Value);
        Assert.Single(roots[0].Children);
        Assert.Equal("lower/a.nkg", roots[0].Children[0].Value);

        Assert.True(roots[1].IsBranch);
        Assert.Equal("upper", roots[1].Value);

        Assert.False(roots[2].IsBranch);
        Assert.Equal("accent.nkg", roots[2].Value);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsAllSixGlyphDefinitionTypes() {
        var projectDir = Path.Combine(_tempDir, "roundtrip");
        var project    = FontProject.Load(projectDir);
        project.Name   = "RoundTripFont";
        project.Author = "Tester";
        project.Glyphs.Clear();
        project.Files.Clear();

        var comp = new GlyphItem {
            Type              = GlyphDefinitionType.COMPONENT,
            Symbol            = "A",
            Id                = "comp_a",
            FilePath          = "upper/A.nkg",
            Baseline          = 1,
            Styles            = NKTextStyles.BOLD | NKTextStyles.ITALIC,
            Mask              = "custom-forg: '#', space",
            AlignPoints       = "(1, 0)",
            AlignPointMarkers = "*",
            AlignPointReplace = "bckg, *: #"
        };

        var lig = new GlyphItem {
            Type     = GlyphDefinitionType.LIGATURE,
            Symbol   = "fi",
            Id       = "lig_fi",
            FilePath = "lig/fi.nkg",
            Baseline = 0
        };

        var cmp = new GlyphItem {
            Type        = GlyphDefinitionType.COMPOUND,
            Symbol      = "Á",
            Id          = "cmp_acute_a",
            Main        = "comp_a",
            Secondary   = "accent",
            Align       = "top",
            AlignPoints = "(1, 0)",
            Styles      = NKTextStyles.BOLD
        };

        var autoCmp = new GlyphItem {
            Type               = GlyphDefinitionType.AUTO_COMPOUND,
            Symbol             = "'",
            Base               = "comp_a",
            IsBaseMain         = false,
            SecondaryAfterBase = true,
            Align              = "custom: ^",
            ApplicableGroups   = "BASIC_VOWELS_UPPER, NUMBERS",
            ApplicableChars    = "AE",
            Styles             = NKTextStyles.UNDERLINE
        };

        var underline = new GlyphItem {
            Type         = GlyphDefinitionType.UNDERLINE,
            FilePath     = "effects/underline.nkg",
            Baseline     = -1,
            AboveLetters = true,
            Mask         = "forg"
        };

        var strike = new GlyphItem {
            Type     = GlyphDefinitionType.STRIKETHROUGH,
            FilePath = "effects/strike.nkg",
            Baseline = 0
        };

        project.BindGlyphToFile(comp);
        project.BindGlyphToFile(lig);
        project.BindGlyphToFile(underline);
        project.BindGlyphToFile(strike);
        project.Glyphs.AddRange([comp, lig, cmp, autoCmp, underline, strike]);

        project.Save();

        var reloaded = FontProject.Load(projectDir);
        Assert.Equal(6, reloaded.Glyphs.Count);

        var rComp = reloaded.Glyphs.Single(g => g.Type == GlyphDefinitionType.COMPONENT);
        Assert.Equal("A",                                     rComp.Symbol);
        Assert.Equal("comp_a",                                rComp.Id);
        Assert.Equal("upper/A.nkg",                           rComp.FilePath);
        Assert.Equal(1,                                       rComp.Baseline);
        Assert.Equal(NKTextStyles.BOLD | NKTextStyles.ITALIC, rComp.Styles);
        Assert.Equal("custom-forg: '#', space",               rComp.Mask);
        Assert.Equal("(1, 0)",                                rComp.AlignPoints);
        Assert.Equal("*",                                     rComp.AlignPointMarkers);
        Assert.Equal("bckg, *: #",                            rComp.AlignPointReplace);

        var rLig = reloaded.Glyphs.Single(g => g.Type == GlyphDefinitionType.LIGATURE);
        Assert.Equal("fi",     rLig.Symbol);
        Assert.Equal("lig_fi", rLig.Id);

        var rCmp = reloaded.Glyphs.Single(g => g.Type == GlyphDefinitionType.COMPOUND);
        Assert.Equal("Á",      rCmp.Symbol);
        Assert.Equal("comp_a", rCmp.Main);
        Assert.Equal("accent", rCmp.Secondary);
        Assert.Equal("top",    rCmp.Align);

        var rAuto = reloaded.Glyphs.Single(g => g.Type == GlyphDefinitionType.AUTO_COMPOUND);
        Assert.Equal("'",      rAuto.Symbol);
        Assert.Equal("comp_a", rAuto.Base);
        Assert.False(rAuto.IsBaseMain);
        Assert.True(rAuto.SecondaryAfterBase);
        Assert.Equal("custom: ^", rAuto.Align);
        Assert.Contains("BASIC_VOWELS_UPPER", rAuto.ApplicableGroups);
        Assert.Equal("AE", rAuto.ApplicableChars);

        var rUnder = reloaded.Glyphs.Single(g => g.Type == GlyphDefinitionType.UNDERLINE);
        Assert.True(rUnder.AboveLetters);
        Assert.Equal(-1,     rUnder.Baseline);
        Assert.Equal("forg", rUnder.Mask);

        var rStrike = reloaded.Glyphs.Single(g => g.Type == GlyphDefinitionType.STRIKETHROUGH);
        Assert.Equal("effects/strike.nkg", rStrike.FilePath);
    }

    [Fact]
    public void GetLinkedGlyphs_AndSharedFileEdit_SynchronizesLinkedGlyphs() {
        var project = FontProject.Load(Path.Combine(_tempDir, "linked"));
        var g1      = new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Symbol = "A", FilePath = "shared/block.nkg" };
        var g2      = new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Symbol = "B", FilePath = "shared\\block.nkg" };

        project.BindGlyphToFile(g1);
        project.BindGlyphToFile(g2);
        project.Glyphs.Add(g1);
        project.Glyphs.Add(g2);

        var linked = project.GetLinkedGlyphs("shared/block.nkg");
        Assert.Equal(2, linked.Count);

        var file = project.GetOrCreateFile("shared/block.nkg");
        file.SetCell(0, 0, '@');

        Assert.Equal('@', g1.GetCell(0, 0));
        Assert.Equal('@', g2.GetCell(0, 0));
    }

    [Fact]
    public void GlyphMapView_RendersAllSixTypesWithoutException() {
        var projectDir = Path.Combine(_tempDir, "render_map");
        var project    = FontProject.Load(projectDir);
        project.Glyphs.Clear();

        project.Glyphs.AddRange(
            [
                new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Symbol       = "A", FilePath  = "A.nkg", Lines        = ["###", "# #"] },
                new GlyphItem { Type = GlyphDefinitionType.LIGATURE, Symbol        = "fi", FilePath = "fi.nkg", Lines       = ["##"] },
                new GlyphItem { Type = GlyphDefinitionType.COMPOUND, Symbol        = "Á", Main      = "A", Secondary        = "'", Align = "top" },
                new GlyphItem { Type = GlyphDefinitionType.AUTO_COMPOUND, Symbol   = "'", Base      = "A", ApplicableGroups = "BASIC_VOWELS_UPPER" },
                new GlyphItem { Type = GlyphDefinitionType.UNDERLINE, FilePath     = "u.nkg", Lines = ["___"], AboveLetters = false },
                new GlyphItem { Type = GlyphDefinitionType.STRIKETHROUGH, FilePath = "s.nkg", Lines = ["---"] }
            ]
        );

        foreach (var g in project.Glyphs.Where(g => g.HasFile))
            project.BindGlyphToFile(g);

        var       state  = new EditorState(project);
        using var canvas = new NKCharCanvas(120, 35);
        var       hitMap = new HitMap();

        for (var idx = 0; idx < project.Glyphs.Count; idx++) {
            state.SelectedGlyphIndex = idx;
            hitMap.Clear();
            var view = GlyphMapView.Build(state, () => { });

            var shell = new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                alignItems: FlexAlign.STRETCH,
                children: new IElement[] {
                    new Text(new AnsiString("Header")),
                    Flex.Item(view, 1, Dimension.Chars(0)),
                    new Text(new AnsiString("Footer"))
                }
            );

            shell.Render(new RenderContext(canvas, hitMap), new Size2D(120, 35));
            hitMap.Commit();

            // Verify left & right panes both actually drew border / content (not 0-width blank)
            Assert.Equal('┌', canvas.Data[0, 2].Char);
            Assert.NotEqual(' ', canvas.Data[55, 2].Char);
        }
    }

    [Fact]
    public void GlyphEditorView_FileTreeScrollsWhenProjectHasManyFiles() {
        var projectDir = Path.Combine(_tempDir, "scroll_tree");
        Directory.CreateDirectory(projectDir);
        File.WriteAllText(Path.Combine(projectDir, "manifest.nkfont"), "<FontManifest><Config>Config.xml</Config><Map>Map.xml</Map></FontManifest>");
        File.WriteAllText(Path.Combine(projectDir, "Config.xml"),      "<FontConfig xmlns=\"https://neokolors.krykom.dev/schemas/NKFont/v3/FontConfig\"><Name>ScrollTest</Name></FontConfig>");
        File.WriteAllText(Path.Combine(projectDir, "Map.xml"),         "<FontMap xmlns=\"https://neokolors.krykom.dev/schemas/NKFont/v3/FontMap\"/>");

        for (var i = 0; i < 30; i++)
            File.WriteAllText(Path.Combine(projectDir, $"glyph_{i:D2}.nkg"), "#");

        var project = FontProject.Load(projectDir);
        var state   = new EditorState(project);

        using var canvas = new NKCharCanvas(100, 14);
        var       hitMap = new HitMap();

        IElement WrapShell(IElement inner) {
            return new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                alignItems: FlexAlign.STRETCH,
                children: new IElement[] {
                    new Text(new AnsiString("Header")),
                    Flex.Item(inner, 1, Dimension.Chars(0)),
                    new Text(new AnsiString("Footer"))
                }
            );
        }

        hitMap.Clear();
        WrapShell(GlyphEditorView.Build(state, _ => { })).Render(new RenderContext(canvas, hitMap), new Size2D(100, 14));
        hitMap.Commit();

        Assert.Equal(0, state.FileTreeScrollY.Value);

        // Left tree pane outer border and right editor pane outer border both rendered non-empty
        Assert.Equal('┌', canvas.Data[0, 2].Char);
        Assert.Equal('┌', canvas.Data[29, 2].Char);

        var dispatcher = new ElementsMouseDispatcher();

        dispatcher.Dispatch(
            hitMap,
            new MouseEventArgs(
                MouseButton.WHEEL_DOWN,
                KeyModifiers.NONE,
                new Point2D(6, 5),
                false,
                false
            )
        );

        Assert.Equal(3, state.FileTreeScrollY.Value);

        // Next render preserves wheel scroll offset instead of snapping back to active item 0
        hitMap.Clear();
        WrapShell(GlyphEditorView.Build(state, _ => { })).Render(new RenderContext(canvas, hitMap), new Size2D(100, 14));
        hitMap.Commit();

        Assert.Equal(3,            state.FileTreeScrollY.Value);
        Assert.Equal(string.Empty, TreeViewStyle.FileTree.BranchIcon);
        Assert.Equal(string.Empty, TreeViewStyle.FileTree.ItemIcon);
    }

    [Fact]
    public void GlyphMapView_ListUsesFullSpace_AndPreservesScrollAcrossMouseMoveAndClick() {
        var project = FontProject.Load(Path.Combine(_tempDir, "map_scroll"));
        project.Glyphs.Clear();

        for (var i = 0; i < 40; i++) {
            var sym = ((char)('A' + i % 26)).ToString() + i;
            var g   = new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Symbol = sym, FilePath = $"g_{i:D2}.nkg", Lines = ["#"] };
            project.BindGlyphToFile(g);
            project.Glyphs.Add(g);
        }

        var       state  = new EditorState(project) { SelectedGlyphIndex = 0 };
        using var canvas = new NKCharCanvas(120, 35);
        var       hitMap = new HitMap();

        IElement WrapShell(IElement inner) {
            return new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                alignItems: FlexAlign.STRETCH,
                children: new IElement[] {
                    new Text(new AnsiString("Header")),
                    Flex.Item(inner, 1, Dimension.Chars(0)),
                    new Text(new AnsiString("Footer"))
                }
            );
        }

        hitMap.Clear();
        WrapShell(GlyphMapView.Build(state, () => { })).Render(new RenderContext(canvas, hitMap), new Size2D(120, 35));
        hitMap.Commit();

        // Must expand beyond old PAGE_SIZE=14 to fill vertical space
        Assert.NotNull(state.ActiveGlyphListScrollViewer);
        Assert.True(state.ActiveGlyphListScrollViewer!.ViewportHeight > 14);

        var dispatcher = new ElementsMouseDispatcher();

        dispatcher.Dispatch(
            hitMap,
            new MouseEventArgs(
                MouseButton.WHEEL_DOWN,
                KeyModifiers.NONE,
                new Point2D(10, 12),
                false,
                false
            )
        );

        var scrolled = state.GlyphsScrollY.Value;
        Assert.True(scrolled > 0);

        // Simulate mouse move -> rebuild & re-render must preserve scroll
        dispatcher.Dispatch(
            hitMap,
            new MouseEventArgs(
                MouseButton.RELEASE,
                KeyModifiers.NONE,
                new Point2D(12, 13),
                false,
                true
            )
        );

        hitMap.Clear();
        WrapShell(GlyphMapView.Build(state, () => { })).Render(new RenderContext(canvas, hitMap), new Size2D(120, 35));
        hitMap.Commit();
        Assert.Equal(scrolled, state.GlyphsScrollY.Value);

        // Simulate clicking a visible row -> selects it without jumping back to top
        dispatcher.Dispatch(
            hitMap,
            new MouseEventArgs(
                MouseButton.LEFT,
                KeyModifiers.NONE,
                new Point2D(12, 11),
                false,
                false
            )
        );

        dispatcher.Dispatch(
            hitMap,
            new MouseEventArgs(
                MouseButton.LEFT,
                KeyModifiers.NONE,
                new Point2D(12, 11),
                true,
                false
            )
        );

        hitMap.Clear();
        WrapShell(GlyphMapView.Build(state, () => { })).Render(new RenderContext(canvas, hitMap), new Size2D(120, 35));
        hitMap.Commit();

        Assert.Equal(scrolled, state.GlyphsScrollY.Value);
        Assert.True(state.SelectedGlyphIndex >= scrolled);

        // Select row 0 and scroll down past it: its selection background must NOT leak above/below viewport or onto borders
        state.SelectedGlyphIndex  = 0;
        state.GlyphsScrollY.Value = 5;
        canvas.Clean();
        hitMap.Clear();
        WrapShell(GlyphMapView.Build(state, () => { })).Render(new RenderContext(canvas, hitMap), new Size2D(120, 35));
        hitMap.Commit();

        for (var y = 0; y < 35; y++) {
            // Left outer border column (x = 0) must never receive selection background
            Assert.NotEqual(NKColor.DarkGray, canvas.Data[0, y].Style.BColor);
            Assert.NotEqual(NKColor.Cyan,     canvas.Data[0, y].Style.BColor);
        }

        // Outer top border (y=2), Search filter bar (y=3), and column header (y=6) must never receive list row selection background
        foreach (var y in new[] { 2, 3, 6 })
            for (var x = 1; x < 40; x++) {
                Assert.NotEqual(NKColor.DarkGray, canvas.Data[x, y].Style.BColor);
                Assert.NotEqual(NKColor.Cyan,     canvas.Data[x, y].Style.BColor);
            }
    }

    [Fact]
    public void ModalsView_RendersAllModalsWithBuiltinInputsWithoutException() {
        var       project = FontProject.Load(Path.Combine(_tempDir, "modals"));
        var       state   = new EditorState(project);
        using var canvas  = new NKCharCanvas(100, 32);
        var       hitMap  = new HitMap();

        // 1. NEW_GLYPH modal uses ModalNewSymbolInput & auto-suggests file path
        state.OpenNewGlyphModal();
        Assert.Equal(ModalDialogType.NEW_GLYPH, state.Modal);

        hitMap.Clear();
        var newGlyphModal = ModalsView.BuildModal(state, () => { }, () => { });
        Assert.NotNull(newGlyphModal);

        new Popup(new Text(new AnsiString("bg")), newGlyphModal, true)
            .Render(new RenderContext(canvas, hitMap), new Size2D(100, 32));

        hitMap.Commit();

        // Simulate typing 'Z' into ModalNewSymbolInput via ElementsKeyboardDispatcher
        var dispatcher = new ElementsKeyboardDispatcher { RootElement = newGlyphModal };
        dispatcher.SetFocus(state.ModalNewSymbolInput);
        Assert.True(dispatcher.Dispatch(new KeyEventArgs(KeyCode.Z, KeyModifiers.NONE, 'Z', true)));
        Assert.Equal("Z",               state.ModalNewSymbolInput.Text.AsT);
        Assert.Equal("uppercase/Z.nkg", state.ModalNewFileInput.Text.AsT);

        // 2. NEW_FILE modal
        state.OpenNewFileModal("extra/test.nkg");
        hitMap.Clear();
        var newFileModal = ModalsView.BuildModal(state, () => { }, () => { });
        Assert.NotNull(newFileModal);

        new Popup(new Text(new AnsiString("bg")), newFileModal, true)
            .Render(new RenderContext(canvas, hitMap), new Size2D(100, 32));

        hitMap.Commit();

        // 3. MESSAGE, ABOUT, and CONFIRM_EXIT modals
        foreach (var kind in new[] { ModalDialogType.MESSAGE, ModalDialogType.ABOUT, ModalDialogType.CONFIRM_EXIT }) {
            state.Modal        = kind;
            state.ModalMessage = "Build completed.";
            hitMap.Clear();
            var modal = ModalsView.BuildModal(state, () => { }, () => { });
            Assert.NotNull(modal);

            new Popup(new Text(new AnsiString("bg")), modal, true)
                .Render(new RenderContext(canvas, hitMap), new Size2D(100, 32));

            hitMap.Commit();
        }
    }

    private static void WriteMinimalFontFiles(string dir, string mapContent, string? configOverride = null) {
        Directory.CreateDirectory(dir);
        Directory.CreateDirectory(Path.Combine(dir, "glyphs"));

        var config = configOverride ?? """
                                       <FontConfig xmlns="https://neokolors.krykom.dev/schemas/NKFont/v3/FontConfig">
                                           <Name>DiagFont</Name>
                                           <Ligatures>true</Ligatures>
                                           <LetterSpacing>1</LetterSpacing>
                                           <Leading>0</Leading>
                                           <Variable>
                                               <Kerning>false</Kerning>
                                               <WordSpacing>4</WordSpacing>
                                           </Variable>
                                           <Defaults />
                                       </FontConfig>
                                       """;

        File.WriteAllText(Path.Combine(dir, "manifest.nkfont"), "<FontManifest><Config>Config.xml</Config><Map>Map.xml</Map></FontManifest>");
        File.WriteAllText(Path.Combine(dir, "Config.xml"),      config);
        File.WriteAllText(Path.Combine(dir, "Map.xml"),         mapContent);
    }

    [Fact]
    public void TryDeserializeXml_MissingGlyphFile_ReportsGlyphSymbolAndFilePath() {
        var dir = Path.Combine(_tempDir, "missing_glyph");

        WriteMinimalFontFiles(
            dir,
            """
            <FontMap xmlns="https://neokolors.krykom.dev/schemas/NKFont/v3/FontMap">
                <Component Symbol="A" File="glyphs/A.nkg" />
            </FontMap>
            """
        );

        var result = NKFontSerializer.TryDeserializeXml(dir);

        Assert.False(result.Success);
        Assert.Null(result.Font);

        Assert.Contains(
            result.Errors,
            e =>
                e.Contains("symbol='A'",   StringComparison.Ordinal) &&
                e.Contains("glyphs/A.nkg", StringComparison.Ordinal) &&
                e.Contains("not found",    StringComparison.OrdinalIgnoreCase)
        );
    }

    [Fact]
    public void TryDeserializeXml_DuplicateIdAndSymbol_IdentifiesCollidingGlyphs() {
        var dupIdDir = Path.Combine(_tempDir, "dup_id");

        WriteMinimalFontFiles(
            dupIdDir,
            """
            <FontMap xmlns="https://neokolors.krykom.dev/schemas/NKFont/v3/FontMap">
                <Component Symbol="A" Id="shared_id" File="glyphs/A.nkg" />
                <Component Symbol="B" Id="shared_id" File="glyphs/B.nkg" />
            </FontMap>
            """
        );

        File.WriteAllText(Path.Combine(dupIdDir, "glyphs", "A.nkg"), "#");
        File.WriteAllText(Path.Combine(dupIdDir, "glyphs", "B.nkg"), "@");

        var dupIdRes = NKFontSerializer.TryDeserializeXml(dupIdDir);
        Assert.False(dupIdRes.Success);

        Assert.Contains(
            dupIdRes.Errors,
            e =>
                e.Contains("Duplicate glyph ID 'shared_id'", StringComparison.Ordinal) &&
                e.Contains("symbol='B'",                     StringComparison.Ordinal) &&
                e.Contains("symbol='A'",                     StringComparison.Ordinal)
        );

        var dupSymDir = Path.Combine(_tempDir, "dup_sym");

        WriteMinimalFontFiles(
            dupSymDir,
            """
            <FontMap xmlns="https://neokolors.krykom.dev/schemas/NKFont/v3/FontMap">
                <Component Symbol="A" Id="first_a" File="glyphs/A1.nkg" />
                <Component Symbol="A" Id="second_a" File="glyphs/A2.nkg" />
            </FontMap>
            """
        );

        File.WriteAllText(Path.Combine(dupSymDir, "glyphs", "A1.nkg"), "#");
        File.WriteAllText(Path.Combine(dupSymDir, "glyphs", "A2.nkg"), "@");

        var dupSymRes = NKFontSerializer.TryDeserializeXml(dupSymDir);
        Assert.False(dupSymRes.Success);

        Assert.Contains(
            dupSymRes.Errors,
            e =>
                e.Contains("Duplicate glyph symbol 'A'", StringComparison.Ordinal) &&
                e.Contains("first_a",                    StringComparison.Ordinal) &&
                e.Contains("second_a",                   StringComparison.Ordinal)
        );
    }

    [Fact]
    public void TryDeserializeXml_UnresolvedReferenceAndCycle_ReportExactChainAndTarget() {
        var missingRefDir = Path.Combine(_tempDir, "missing_ref");

        WriteMinimalFontFiles(
            missingRefDir,
            """
            <FontMap xmlns="https://neokolors.krykom.dev/schemas/NKFont/v3/FontMap">
                <Component Symbol="A" File="glyphs/A.nkg" />
                <Compound Symbol="Ä" Main="A" Secondary="no_such_accent" Align="top" />
            </FontMap>
            """
        );

        File.WriteAllText(Path.Combine(missingRefDir, "glyphs", "A.nkg"), "#");

        var missingRefRes = NKFontSerializer.TryDeserializeXml(missingRefDir);
        Assert.False(missingRefRes.Success);

        Assert.Contains(
            missingRefRes.Errors,
            e =>
                e.Contains("symbol='Ä'",                             StringComparison.Ordinal) &&
                e.Contains("'Secondary' reference 'no_such_accent'", StringComparison.Ordinal)
        );

        var cycleDir = Path.Combine(_tempDir, "cycle");

        WriteMinimalFontFiles(
            cycleDir,
            """
            <FontMap xmlns="https://neokolors.krykom.dev/schemas/NKFont/v3/FontMap">
                <Compound Symbol="X" Id="node_x" Main="node_y" Secondary="node_y" Align="top" />
                <Compound Symbol="Y" Id="node_y" Main="node_x" Secondary="node_x" Align="top" />
            </FontMap>
            """
        );

        var cycleRes = NKFontSerializer.TryDeserializeXml(cycleDir);
        Assert.False(cycleRes.Success);

        Assert.Contains(
            cycleRes.Errors,
            e =>
                e.Contains("Cyclic glyph reference detected", StringComparison.Ordinal) &&
                e.Contains("symbol='X'",                      StringComparison.Ordinal) &&
                e.Contains("symbol='Y'",                      StringComparison.Ordinal)
        );
    }

    [Fact]
    public void TryDeserializeXml_MissingAlignPointAndEmptyGlyph_ReportPreciseLocations() {
        var apDir = Path.Combine(_tempDir, "missing_align_point");

        WriteMinimalFontFiles(
            apDir,
            """
            <FontMap xmlns="https://neokolors.krykom.dev/schemas/NKFont/v3/FontMap">
                <Component Symbol="A" File="glyphs/A.nkg" />
                <Component Symbol="^" Id="hat" File="glyphs/hat.nkg" />
                <Compound Symbol="Â" Main="A" Secondary="hat" Align="custom: 1" />
            </FontMap>
            """
        );

        File.WriteAllText(Path.Combine(apDir, "glyphs", "A.nkg"),   "#");
        File.WriteAllText(Path.Combine(apDir, "glyphs", "hat.nkg"), "^");

        var apRes = NKFontSerializer.TryDeserializeXml(apDir);
        Assert.False(apRes.Success);

        Assert.Contains(
            apRes.Errors,
            e =>
                e.Contains("symbol='Â'",                       StringComparison.Ordinal) &&
                e.Contains("does not contain align point '1'", StringComparison.Ordinal)
        );

        var emptyDir = Path.Combine(_tempDir, "empty_glyph");

        WriteMinimalFontFiles(
            emptyDir,
            """
            <FontMap xmlns="https://neokolors.krykom.dev/schemas/NKFont/v3/FontMap">
                <Component Symbol="B" File="glyphs/B.nkg" />
            </FontMap>
            """
        );

        File.WriteAllText(Path.Combine(emptyDir, "glyphs", "B.nkg"), "   \n   ");

        var emptyRes = NKFontSerializer.TryDeserializeXml(emptyDir);
        Assert.False(emptyRes.Success);

        Assert.Contains(
            emptyRes.Errors,
            e =>
                e.Contains("symbol='B'",                    StringComparison.Ordinal) &&
                e.Contains("glyphs/B.nkg",                  StringComparison.Ordinal) &&
                e.Contains("no visible foreground content", StringComparison.Ordinal)
        );
    }

    [Fact]
    public void TryDeserializeXml_MalformedXmlAndInvalidAttribute_ReportFileLineAndColumn() {
        var syntaxDir = Path.Combine(_tempDir, "bad_xml");

        WriteMinimalFontFiles(
            syntaxDir,
            """
            <FontMap xmlns="https://neokolors.krykom.dev/schemas/NKFont/v3/FontMap">
                <Component Symbol="A" File="glyphs/A.nkg"
            </FontMap>
            """
        );

        var syntaxRes = NKFontSerializer.TryDeserializeXml(syntaxDir);
        Assert.False(syntaxRes.Success);

        Assert.Contains(
            syntaxRes.Errors,
            e =>
                e.Contains("Map.xml(",           StringComparison.Ordinal) &&
                e.Contains("Invalid XML syntax", StringComparison.Ordinal)
        );

        var attrDir = Path.Combine(_tempDir, "bad_attr");

        WriteMinimalFontFiles(
            attrDir,
            """
            <FontMap xmlns="https://neokolors.krykom.dev/schemas/NKFont/v3/FontMap">
                <Component Symbol="A" File="glyphs/A.nkg" Mask="not_a_valid_mask" />
            </FontMap>
            """
        );

        File.WriteAllText(Path.Combine(attrDir, "glyphs", "A.nkg"), "#");

        var attrRes = NKFontSerializer.TryDeserializeXml(attrDir);
        Assert.False(attrRes.Success);

        Assert.Contains(
            attrRes.Errors,
            e =>
                e.Contains("Map.xml(2,",       StringComparison.Ordinal) &&
                e.Contains("not_a_valid_mask", StringComparison.Ordinal)
        );
    }

    [Fact]
    public void FontProject_Compile_ThrowsDetailedDiagnostic_AndMessageModalWrapsCleanly() {
        var projDir = Path.Combine(_tempDir, "proj_compile_err");
        var project = FontProject.Load(projDir);
        project.Name = "BrokenFont";

        project.Glyphs.Add(
            new GlyphItem {
                Type      = GlyphDefinitionType.COMPOUND,
                Symbol    = "Ä",
                Main      = "A",
                Secondary = "missing_acc",
                Align     = "top"
            }
        );

        var ex = Assert.Throws<InvalidOperationException>(() => project.Compile());
        Assert.Contains("symbol='Ä'",  ex.Message, StringComparison.Ordinal);
        Assert.Contains("missing_acc", ex.Message, StringComparison.Ordinal);

        // Long multi-line diagnostic renders inside MESSAGE modal without clipping or throwing
        var state = new EditorState(project) {
            Modal        = ModalDialogType.MESSAGE,
            ModalMessage = $"Failed to compile font:\n{ex.Message}"
        };

        using var canvas = new NKCharCanvas(100, 32);
        var       hitMap = new HitMap();
        var       modal  = ModalsView.BuildModal(state, () => { }, () => { });
        Assert.NotNull(modal);

        new Popup(new Text(new AnsiString("bg")), modal, true)
            .Render(new RenderContext(canvas, hitMap), new Size2D(100, 32));

        hitMap.Commit();
    }

    [Fact]
    public void GlyphMapView_UsesBorderlessTable_WithAlignedColumnsAndRowSelection() {
        var project = FontProject.Load(Path.Combine(_tempDir, "table_map"));
        project.Glyphs.Clear();
        project.Files.Clear();

        var g0 = new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Symbol = "A", FilePath = "upper/A.nkg", Lines = ["#"] };
        var g1 = new GlyphItem { Type = GlyphDefinitionType.COMPOUND, Symbol  = "Ä", Main     = "A", Secondary       = "dots", Align = "top" };
        project.BindGlyphToFile(g0);
        project.Glyphs.Add(g0);
        project.Glyphs.Add(g1);

        var       state  = new EditorState(project) { SelectedGlyphIndex = 0 };
        using var canvas = new NKCharCanvas(120, 30);
        var       hitMap = new HitMap();

        hitMap.Clear();
        GlyphMapView.Build(state, () => { }).Render(new RenderContext(canvas, hitMap), new Size2D(120, 30));
        hitMap.Commit();

        Assert.NotNull(state.ActiveGlyphListScrollViewer);
        var table = Assert.IsType<Table>(state.ActiveGlyphListScrollViewer!.Element.AsT);
        Assert.Equal(NKTableStyle.Borderless, table.Style.AsT);
        Assert.True(table.StickyHeader.AsT);
        Assert.NotNull(table.Headers.AsT);
        Assert.Equal(4, table.Headers.AsT!.Count);
        Assert.Equal(4, table.Data.AsT.XCount);
        Assert.Equal(2, table.Data.AsT.YCount);

        // No box-drawing table separators rendered inside the inner glyph table viewport
        for (var y = 3; y <= 8; y++)
        for (var x = 2; x < 42; x++) {
            var ch = canvas.Data[x, y].Char;
            Assert.NotEqual('│', ch);
            Assert.NotEqual('─', ch);
            Assert.NotEqual('┼', ch);
        }

        // With more rows and scrolled down, header stays pinned at top of ScrollViewer viewport
        for (var i = 0; i < 30; i++) {
            var extra = new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Symbol = ((char)('a' + i % 26)).ToString() + i, FilePath = $"e_{i}.nkg", Lines = ["#"] };
            project.BindGlyphToFile(extra);
            project.Glyphs.Add(extra);
        }

        state.GlyphsScrollY.Value = 5;
        canvas.Clean();
        hitMap.Clear();
        GlyphMapView.Build(state, () => { }).Render(new RenderContext(canvas, hitMap), new Size2D(120, 20));
        hitMap.Commit();

        // Find sticky "Symbol" header row and verify scrolled row below it
        var headerY = -1;

        for (var y = 0; y < 20; y++) {
            var rowText = ReadCanvasRow(canvas, y, 48);

            if (rowText.Contains("Symbol", StringComparison.Ordinal) && rowText.Contains("Type", StringComparison.Ordinal)) {
                headerY = y;

                break;
            }
        }

        Assert.True(headerY > 0);
        var nextRowText = ReadCanvasRow(canvas, headerY + 1, 48);
        Assert.Contains("e_3.nkg", nextRowText, StringComparison.Ordinal); // 2 initial + index 3 = 5th scrolled item directly below sticky header
    }

    private static string ReadCanvasRow(NKCharCanvas canvas, int y, int width) {
        var chars = new char[width];

        for (var x = 0; x < width; x++)
            chars[x] = canvas.Data[x, y].Char;

        return new string(chars);
    }

    private static string ReadCanvasBlock(NKCharCanvas canvas, int startY, int count, int width) {
        var rows = new string[count];

        for (var i = 0; i < count; i++)
            rows[i] = ReadCanvasRow(canvas, startY + i, width);

        return string.Join("\n", rows);
    }

    [Fact]
    public void GlyphMapView_CategoryAndStylesUseDropdowns_IncludingMultiSelect() {
        var project = FontProject.Load(Path.Combine(_tempDir, "dropdowns_map"));
        project.Glyphs.Clear();
        project.Files.Clear();

        var gComp = new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Symbol = "A", FilePath  = "upper/A.nkg", Lines = ["#"] };
        var gLig  = new GlyphItem { Type = GlyphDefinitionType.LIGATURE, Symbol  = "fi", FilePath = "lig/fi.nkg", Lines  = ["##"] };
        project.BindGlyphToFile(gComp);
        project.BindGlyphToFile(gLig);
        project.Glyphs.Add(gComp);
        project.Glyphs.Add(gLig);

        var       state  = new EditorState(project) { SelectedGlyphIndex = 0 };
        using var canvas = new NKCharCanvas(120, 35);
        var       hitMap = new HitMap();

        // 1. Category filter dropdown renders closed by default; old category buttons are hidden
        hitMap.Clear();
        GlyphMapView.Build(state, () => { }).Render(new RenderContext(canvas, hitMap), new Size2D(120, 35));
        hitMap.Commit();

        var filterAreaDump = ReadCanvasBlock(canvas, 1, 4, 45);
        Assert.Contains("Filter:", filterAreaDump, StringComparison.Ordinal);
        Assert.DoesNotContain("[Cmpnd]", filterAreaDump, StringComparison.Ordinal);

        // Open category dropdown and pick Ligatures
        state.CategoryDropdownOpen.Value = true;
        canvas.Clean();
        hitMap.Clear();
        GlyphMapView.Build(state, () => { }).Render(new RenderContext(canvas, hitMap), new Size2D(120, 35));
        hitMap.Commit();

        var fullDump = ReadCanvasBlock(canvas, 0, 20, 50);
        Assert.Contains("Ligatures", fullDump, StringComparison.Ordinal);

        state.CategoryFilterList.ToggleOrSelectAt(5); // Ligatures
        Assert.Equal(GlyphCategory.LIGATURES, state.CategoryFilter);
        Assert.False(state.CategoryDropdownOpen.Value);
        Assert.Single(state.GetFilteredGlyphs());

        // 2. Styles multiselect dropdown toggles multiple NKTextStyles flags
        state.StylesDropdownOpen.Value = true;
        canvas.Clean();
        hitMap.Clear();
        GlyphMapView.Build(state, () => { }).Render(new RenderContext(canvas, hitMap), new Size2D(120, 35));
        hitMap.Commit();

        state.GlyphStylesList.ToggleOrSelectAt(0); // Bold
        state.GlyphStylesList.ToggleOrSelectAt(2); // Italic

        Assert.Equal(NKTextStyles.BOLD | NKTextStyles.ITALIC, gLig.Styles);
        Assert.Equal("Bold, Italic",                          state.GlyphStylesLabel.Value.Plain);
        Assert.True(state.StylesDropdownOpen.Value); // Stays open for multiselect toggling
    }

    [Fact]
    public void GlyphEditorView_GaplessCanvas_SizeNumberInputs_AndDistinguishableSpecialCells() {
        var project = FontProject.Load(Path.Combine(_tempDir, "reworked_editor"));
        project.Glyphs.Clear();
        project.Files.Clear();
        project.AlignPointMarkers = "*";
        project.Mask              = "custom-forg: '#', custom-bckg: '.', space";

        var g = new GlyphItem {
            Type     = GlyphDefinitionType.COMPONENT,
            Symbol   = "A",
            FilePath = "upper/A.nkg",
            Lines    = ["#.*", "@#."]
        };

        project.BindGlyphToFile(g);
        project.Glyphs.Add(g);

        var state = new EditorState(project);
        state.SelectFile("upper/A.nkg");
        state.CanvasCursor = new Point2D(2, 1); // Put cursor at row 1 col 2 so row 0 cells aren't cursor-overlaid

        using var canvas = new NKCharCanvas(120, 30);
        var       hitMap = new HitMap();

        hitMap.Clear();
        GlyphEditorView.Build(state, _ => { }).Render(new RenderContext(canvas, hitMap), new Size2D(120, 30));
        hitMap.Commit();

        var allText = ReadCanvasBlock(canvas, 0, 30, 120);
        Assert.DoesNotContain("Quick Brush", allText, StringComparison.Ordinal);
        Assert.Contains("upper/A.nkg",         allText, StringComparison.Ordinal);
        Assert.Contains("LINKED GLYPHS",       allText, StringComparison.Ordinal);
        Assert.Contains("┊ [new]",             allText, StringComparison.Ordinal);
        Assert.Contains("METRICS",             allText, StringComparison.Ordinal);
        Assert.Contains("┊ Width:",            allText, StringComparison.Ordinal);
        Assert.Contains("┊ Height:",           allText, StringComparison.Ordinal);
        Assert.Contains("┊ Baseline:",         allText, StringComparison.Ordinal);
        Assert.Contains("EDITOR",              allText, StringComparison.Ordinal);
        Assert.Contains("[Trim]",              allText, StringComparison.Ordinal);
        Assert.Contains("[Clear]",             allText, StringComparison.Ordinal);
        Assert.Contains("ALIGN POINTS",        allText, StringComparison.Ordinal);
        Assert.Contains("MASKING",             allText, StringComparison.Ordinal);
        Assert.Contains("┊ Space: background", allText, StringComparison.Ordinal);
        Assert.Contains("┊ Foreground:",       allText, StringComparison.Ordinal);
        Assert.Contains("┊ Background:",       allText, StringComparison.Ordinal);

        // Verify Width/Height/Baseline inputs are aligned on separate rows using the metrics table
        int FindRow(string needle) {
            for (var y = 0; y < 30; y++)
                if (ReadCanvasRow(canvas, y, 120).Contains(needle, StringComparison.Ordinal))
                    return y;

            return -1;
        }

        var widthRow    = FindRow("┊ Width:");
        var heightRow   = FindRow("┊ Height:");
        var baselineRow = FindRow("┊ Baseline:");
        var trimRow     = FindRow("[Trim]");
        var clearRow    = FindRow("[Clear]");

        Assert.True(widthRow    >= 0);
        Assert.True(heightRow   > widthRow);
        Assert.True(baselineRow > heightRow);
        Assert.True(trimRow     > baselineRow);
        Assert.True(clearRow    == trimRow);

        var labelStartX = ReadCanvasRow(canvas,         baselineRow, 120).IndexOf("┊ Baseline:", StringComparison.Ordinal);
        Assert.Equal(labelStartX, ReadCanvasRow(canvas, widthRow,    120).IndexOf("┊ Width:", StringComparison.Ordinal));
        Assert.Equal(labelStartX, ReadCanvasRow(canvas, heightRow,   120).IndexOf("┊ Height:", StringComparison.Ordinal));

        int FindInputStartX(int rowY, string label) {
            var line  = ReadCanvasRow(canvas, rowY, 120);
            var after = line.IndexOf(label, StringComparison.Ordinal) + label.Length;

            while (after < line.Length && line[after] == ' ')
                after++;

            return after;
        }

        var baselineInputX = FindInputStartX(baselineRow,       "┊ Baseline:");
        Assert.Equal(baselineInputX, FindInputStartX(widthRow,  "┊ Width:"));
        Assert.Equal(baselineInputX, FindInputStartX(heightRow, "┊ Height:"));

        // Verify canvas renders cells contiguously without horizontal gaps ("#.*" and "@#")
        var canvasRow0 = -1;

        for (var y = 0; y < 30; y++) {
            var row = ReadCanvasRow(canvas, y, 80);

            if (row.Contains("#.*", StringComparison.Ordinal)) {
                canvasRow0 = y;

                break;
            }
        }

        Assert.True(canvasRow0 >= 0);

        // Locate '#' column on canvasRow0 and inspect adjacent styles (#, ., *) plus normal '@' below (# at row0, @ at row1)
        var row0Str = ReadCanvasRow(canvas, canvasRow0, 80);
        var hashX   = row0Str.IndexOf("#.*", StringComparison.Ordinal);
        Assert.True(hashX >= 0);

        var forgCell   = canvas.Data[hashX, canvasRow0];                 // '#' -> mask foreground
        var bckgCell   = canvas.Data[hashX             + 1, canvasRow0]; // '.' -> mask background
        var alignCell  = canvas.Data[hashX             + 2, canvasRow0]; // '*' -> align point marker
        var normalCell = canvas.Data[hashX, canvasRow0 + 1];             // '@' -> normal cell

        Assert.Equal('#', forgCell.Char);
        Assert.Equal('.', bckgCell.Char);
        Assert.Equal('*', alignCell.Char);
        Assert.Equal('@', normalCell.Char);

        // Align point, mask foreground, mask background, and normal cell all have distinct styles
        Assert.NotEqual(normalCell.Style, forgCell.Style);
        Assert.NotEqual(normalCell.Style, bckgCell.Style);
        Assert.NotEqual(normalCell.Style, alignCell.Style);
        Assert.NotEqual(forgCell.Style,   alignCell.Style);
        Assert.NotEqual(forgCell.Style,   bckgCell.Style);
        Assert.NotEqual(bckgCell.Style,   alignCell.Style);

        // Verify built-in NumberInputs resize the glyph file and adjust Baseline cleanly
        state.EditorWidthInput.SetValue(5);
        state.EditorHeightInput.SetValue(4);
        state.EditorBaselineInput.SetValue(2);
        Assert.Equal(5, state.SelectedFile!.Width);
        Assert.Equal(4, state.SelectedFile!.Height);
        Assert.Equal(2, g.Baseline);
    }

    [Fact]
    public void EditorApp_MapPaneTraversal_StaysScopedAndSwitchesWithCtrlTab() {
        var dir        = Path.Combine(_tempDir, "map_pane_nav");
        var recentFile = Path.Combine(_tempDir, "recent_map.json");
        FontProject.CreateNew(dir, "MapNav");

        var app = new EditorApp(dir, recentFile);
        app.State.ActiveTab = EditorTab.GLYPH_MAP;
        app.RebuildUiForTest();

        Assert.False(app.State.MapConfigPaneFocused);
        Assert.Same(app.State.MapListFocusHost, app.FocusedElement);

        // Tab inside Map Left Pane must cycle back to MapListFocusHost without leaking into Glyph Config
        var seenLeft = new HashSet<IFocusableElement>();

        for (var i = 0; i < 12; i++) {
            app.DispatchKeyForTest(new KeyEventArgs(KeyCode.TAB, KeyModifiers.NONE, '\t'));
            Assert.False(app.State.MapConfigPaneFocused);

            if (app.FocusedElement != null)
                seenLeft.Add(app.FocusedElement);
        }

        Assert.Contains(app.State.MapListFocusHost, seenLeft);
        Assert.Contains(app.State.MapFilterInput,   seenLeft);
        Assert.DoesNotContain(app.State.GlyphTypeButton, seenLeft);

        // Ctrl+Tab switches to Glyph Config Right Pane
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.TAB, KeyModifiers.LEFT_CTRL, '\0'));
        Assert.True(app.State.MapConfigPaneFocused);
        Assert.NotNull(app.FocusedElement);
        Assert.DoesNotContain(app.FocusedElement, seenLeft);

        // Tab inside Glyph Config Right Pane must stay within Right Pane
        for (var i = 0; i < 12; i++) {
            app.DispatchKeyForTest(new KeyEventArgs(KeyCode.TAB, KeyModifiers.NONE, '\t'));
            Assert.True(app.State.MapConfigPaneFocused);
            Assert.NotSame(app.State.MapListFocusHost, app.FocusedElement);
            Assert.NotSame(app.State.MapFilterInput,   app.FocusedElement);
        }

        // Ctrl+Tab switches back to Map Left Pane
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.TAB, KeyModifiers.LEFT_CTRL, '\0'));
        Assert.False(app.State.MapConfigPaneFocused);
    }

    [Fact]
    public void EditorApp_EditorPaneTraversal_CtrlTab_LeafArrows_AndCanvasDraw() {
        var dir        = Path.Combine(_tempDir, "editor_pane_nav");
        var recentFile = Path.Combine(_tempDir, "recent_ed.json");
        FontProject.CreateNew(dir, "EditorNav");

        var app = new EditorApp(dir, recentFile);
        app.State.ActiveTab = EditorTab.GLYPH_EDITOR;
        app.RebuildUiForTest();

        Assert.True(app.State.EditorCanvasPaneFocused);
        Assert.Same(app.State.EditorCanvasFocusHost, app.FocusedElement);

        // Typing on canvas draws into selected file rather than switching tabs or hitting FileTree
        app.State.CanvasCursor = new Point2D(0, 0);
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.D1, KeyModifiers.NONE, '1'));
        Assert.Equal(EditorTab.GLYPH_EDITOR, app.State.ActiveTab);
        Assert.Equal('1',                    app.State.SelectedFile!.GetCell(0, 0));

        // Tab inside Editor Right Pane must NOT leak to FileTreeView
        for (var i = 0; i < 10; i++) {
            app.DispatchKeyForTest(new KeyEventArgs(KeyCode.TAB, KeyModifiers.NONE, '\t'));
            Assert.True(app.State.EditorCanvasPaneFocused);
            Assert.NotSame(app.State.FileTreeView, app.FocusedElement);
        }

        // Ctrl+Tab switches to File Tree Left Pane
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.TAB, KeyModifiers.LEFT_CTRL, '\0'));
        Assert.False(app.State.EditorCanvasPaneFocused);
        Assert.Same(app.State.FileTreeView, app.FocusedElement);

        // ArrowRight in FileTree must not jump focus to Right Pane
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.ARROW_DOWN,  KeyModifiers.NONE, '\0'));
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.ARROW_RIGHT, KeyModifiers.NONE, '\0'));
        Assert.False(app.State.EditorCanvasPaneFocused);
        Assert.Same(app.State.FileTreeView, app.FocusedElement);
    }

    [Fact]
    public void PreviewView_TextInputRenders_DropdownsAndMultiStopRgbGradientWork() {
        var dir        = Path.Combine(_tempDir, "preview_test");
        var recentFile = Path.Combine(_tempDir, "recent_preview.json");
        var proj       = FontProject.CreateNew(dir, "PreviewFont");
        proj.Glyphs.Clear();
        proj.Files.Clear();

        proj.Glyphs.Add(
            new GlyphItem {
                Type     = GlyphDefinitionType.COMPONENT,
                Symbol   = "a",
                FilePath = "lowercase/a.nkg",
                Lines    = ["+###", " ###", " ###"]
            }
        );

        proj.Save();

        var app = new EditorApp(dir, recentFile);
        app.State.ActiveTab = EditorTab.PREVIEW;
        app.RebuildUiForTest();

        // Entering Preview tab focuses PreviewTextInput; typing updates PreviewText
        Assert.Same(app.State.PreviewTextInput, app.FocusedElement);
        app.State.PreviewTextInput.SetText("a");

        // Solid color RGB & named parsing works
        Assert.True(EditorState.TryParseRgbOrNamedColor("#FF4020", out var hexCol));
        Assert.Equal(NKColor.FromRgb(0xFF, 0x40, 0x20), hexCol);
        Assert.True(EditorState.TryParseRgbOrNamedColor("10, 200, 30", out var csvCol));
        Assert.Equal(NKColor.FromRgb(10, 200, 30), csvCol);
        Assert.True(EditorState.TryParseRgbOrNamedColor("rgb(1, 2, 3)", out var rgbCol));
        Assert.Equal(NKColor.FromRgb(1, 2, 3), rgbCol);

        // Default gradient stops are 2 RGB colors; palette colors are disallowed in gradient mode
        Assert.Equal(2, app.State.PreviewGradientStops.Count);
        Assert.All(app.State.PreviewGradientStops, s => Assert.True(s.IsRgb));
        Assert.False(EditorState.TryParseRgbColor("Cyan", out _));

        // Open Solid Colors dropdown: styled preset items must not render raw escape sequences
        app.State.PreviewColorsDropdownOpen.Value = true;

        using (var solidCanvas = new NKCharCanvas(100, 24)) {
            var solidHit = new HitMap();
            solidHit.Clear();
            PreviewView.Build(app.State).Render(new RenderContext(solidCanvas, solidHit), new Size2D(100, 24));
            solidHit.Commit();
            var solidText = ReadCanvasBlock(solidCanvas, 0, 24, 100);
            Assert.Contains("Preset Colors", solidText, StringComparison.Ordinal);
            Assert.Contains("CYAN",          solidText, StringComparison.Ordinal);
            Assert.Contains("DARK_MAGENTA",  solidText, StringComparison.Ordinal);
            Assert.DoesNotContain("\e",   solidText, StringComparison.Ordinal);
            Assert.DoesNotContain("[38;", solidText, StringComparison.Ordinal);
            Assert.DoesNotContain("[0m",  solidText, StringComparison.Ordinal);
        }

        // Switch Mode -> HGRAD: palette presets hidden, palette colors rejected, 3 ordered RGB stops render cleanly
        app.State.SetPreviewColorMode(PreviewColorMode.HGRAD);
        app.State.SetPreviewAlign(HorizontalAlign.CENTER);
        Assert.Equal(2, app.State.PreviewGradientStops.Count);
        Assert.False(app.State.AddGradientStop(NKColor.Yellow));
        Assert.Equal(2, app.State.PreviewGradientStops.Count);

        using (var gradCanvas = new NKCharCanvas(100, 24)) {
            var gradHit = new HitMap();
            gradHit.Clear();
            PreviewView.Build(app.State).Render(new RenderContext(gradCanvas, gradHit), new Size2D(100, 24));
            gradHit.Commit();
            Assert.DoesNotContain("Preset Colors", ReadCanvasBlock(gradCanvas, 0, 24, 100), StringComparison.Ordinal);
        }

        app.State.PreviewGradientStops.Clear();

        app.State.PreviewGradientStops.AddRange(
            [
                NKColor.FromRgb(255, 0,   0),
                NKColor.FromRgb(0,   255, 0),
                NKColor.FromRgb(0,   0,   255)
            ]
        );

        app.State.MoveGradientStop(2, -1); // Reorder: Red, Blue, Green
        Assert.Equal(NKColor.FromRgb(0, 0, 255), app.State.PreviewGradientStops[1]);
        Assert.True(app.State.AddGradientStop(NKColor.FromRgb(255, 255, 0)));
        Assert.Equal(4, app.State.PreviewGradientStops.Count);
        app.State.RemoveGradientStop(3);
        Assert.Equal(3, app.State.PreviewGradientStops.Count);
        app.State.PreviewColorsDropdownOpen.Value = false;
        app.State.PreviewTextInput.SetText("aaa");

        using var canvas = new NKCharCanvas(100, 24);
        var       hitMap = new HitMap();
        hitMap.Clear();
        PreviewView.Build(app.State).Render(new RenderContext(canvas, hitMap), new Size2D(100, 24));
        hitMap.Commit();

        // PreviewTextInput has positive rendered hit bounds and text '#' glyphs appear (without literal '+' align marker)
        var block = ReadCanvasBlock(canvas, 0, 24, 100);
        Assert.Contains("aaa", block, StringComparison.Ordinal);
        Assert.Contains("###", block, StringComparison.Ordinal);
        Assert.DoesNotContain("+###", block, StringComparison.Ordinal);
        Assert.Equal("aaa", app.State.PreviewTextInput.Text.AsT);
        Assert.Contains(hitMap.Targets, t => ReferenceEquals(t.Element, app.State.PreviewTextInput));

        // Multiple distinct gradient colors are present in rendered '#' glyph cells
        var renderedColors = new HashSet<NKColor>();

        for (var y = 7; y < 23; y++)
        for (var x = 1; x < 99; x++) {
            var cell = canvas.Data[x, y];

            if (cell.Char == '#')
                renderedColors.Add(cell.Style.FColor);
        }

        Assert.True(renderedColors.Count >= 2);
    }

    [Fact]
    public void EditorApp_NewOpenSaveAs_AndRecentProjectsWork() {
        var initialDir = Path.Combine(_tempDir, "proj_initial");
        var newDir     = Path.Combine(_tempDir, "proj_created");
        var saveAsDir  = Path.Combine(_tempDir, "proj_saveas");
        var recentFile = Path.Combine(_tempDir, "recent_projects.json");

        FontProject.CreateNew(initialDir, "InitialFont");
        var app = new EditorApp(initialDir, recentFile);

        // Save As copies full project and updates recent projects
        app.State.OpenSaveAsModal();
        Assert.Equal(ModalDialogType.SAVE_AS, app.State.Modal);
        app.State.ModalProjectPathInput.SetText(saveAsDir);
        Assert.True(ModalsView.TrySaveProjectAs(app.State));
        Assert.Equal(Path.GetFullPath(saveAsDir), app.Project.FontDirectory);
        Assert.False(app.Project.IsDirty);
        Assert.True(FontProject.LooksLikeProjectDirectory(saveAsDir));
        Assert.Contains(Path.GetFullPath(saveAsDir), app.State.RecentProjects);

        // New project creates clean scaffolded font on disk & resets UI
        app.State.OpenNewProjectModal();
        Assert.Equal(ModalDialogType.NEW_PROJECT, app.State.Modal);
        app.State.ModalProjectPathInput.SetText(newDir);
        app.State.ModalProjectNameInput.SetText("BrandNewFont");
        Assert.True(ModalsView.TryCreateNewProject(app.State));
        Assert.Equal("BrandNewFont", app.Project.Name);
        Assert.False(app.Project.IsDirty);
        Assert.True(FontProject.LooksLikeProjectDirectory(newDir));

        // Open validates directory & switches back to InitialFont from recent projects
        app.State.OpenOpenProjectModal();
        Assert.Equal(ModalDialogType.OPEN_PROJECT, app.State.Modal);
        Assert.Equal(3,                            app.State.RecentProjects.Count);

        app.State.ModalProjectPathInput.SetText(Path.Combine(_tempDir, "nonexistent_dir"));
        Assert.False(ModalsView.TryOpenProject(app.State));
        Assert.NotNull(app.State.ModalProjectError);

        app.State.ModalProjectPathInput.SetText(initialDir);
        Assert.True(ModalsView.TryOpenProject(app.State));
        Assert.Equal("InitialFont", app.Project.Name);
        Assert.False(app.Project.IsDirty);

        // Dirty project + Ctrl+O prompts confirmation before opening
        app.Project.MarkConfigDirty();
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.O, KeyModifiers.LEFT_CTRL, '\0'));
        Assert.Equal(ModalDialogType.CONFIRM_EXIT,      app.State.Modal);
        Assert.Equal(PendingProjectAction.OPEN_PROJECT, app.State.PendingAfterConfirm);

        // Choosing "Don't save" ('N') proceeds directly to OPEN_PROJECT modal
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.N, KeyModifiers.NONE, 'n'));
        Assert.Equal(ModalDialogType.OPEN_PROJECT, app.State.Modal);
    }

    [Fact]
    public void ProjectModals_ScaleToEightyPercentWidth_AndRenderLongPathsAndRecentItemsCleanly() {
        var initialDir = Path.Combine(_tempDir, "fonts", "nested", "workspace", "DisplaySerifLongProjectName");
        var recentFile = Path.Combine(_tempDir, "recent_large.json");

        FontProject.CreateNew(initialDir, "DisplaySerifLongProjectName");
        var state  = new EditorState(FontProject.Load(initialDir), recentFile);
        var screen = new Size2D(120, 40);
        var layout = new LayoutContext(screen, screen);

        foreach (var modal in (ModalDialogType[])[ModalDialogType.NEW_PROJECT, ModalDialogType.SAVE_AS, ModalDialogType.OPEN_PROJECT]) {
            state.Modal = modal;
            state.ModalProjectPathInput.SetText(initialDir);
            var window = ModalsView.BuildModal(state, () => { }, () => { });
            Assert.NotNull(window);

            var size = window.Measure(layout);
            Assert.Equal(96, size.X); // 80% of 120 columns

            if (modal != ModalDialogType.OPEN_PROJECT)
                continue;

            Assert.Equal(32, size.Y); // 80% of 40 rows
            using var modalCanvas = new NKCharCanvas(screen.X, screen.Y);
            var       modalHit    = new HitMap();
            modalHit.Clear();
            window.Render(new RenderContext(modalCanvas, modalHit), size);
            modalHit.Commit();
            var rendered = ReadCanvasBlock(modalCanvas, 0, size.Y, size.X);
            Assert.Contains("DisplaySerifLongProjectName", rendered, StringComparison.Ordinal);
            Assert.DoesNotContain("\e",   rendered, StringComparison.Ordinal);
            Assert.DoesNotContain("[38;", rendered, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void EditorApp_MouseHover_InvalidatesDirtyModeWithoutRebuildFlicker() {
        var dir        = Path.Combine(_tempDir, "hover_test");
        var recentFile = Path.Combine(_tempDir, "recent_hover.json");
        FontProject.CreateNew(dir, "HoverFont");

        var app = new EditorApp(dir, recentFile);
        app.RenderForTest();
        Assert.False(app.ViewIsDirty);

        var targetX = -1;
        var targetY = -1;

        using (var probeCanvas = new NKCharCanvas(100, 32)) {
            var probeHit = new HitMap();
            probeHit.Clear();
            ConfigView.Build(app.State).Render(new RenderContext(probeCanvas, probeHit), new Size2D(100, 28));
            probeHit.Commit();
            var target = probeHit.Targets.First(t => ReferenceEquals(t.Element, app.State.LigaturesButton));
            targetX = target.GlobalBounds.LowerX;
            targetY = target.GlobalBounds.LowerY + 2; // + header(1) + gap(1)
        }

        // Moving onto button in dirty mode must mark view dirty AND keep exact hovered Button instance alive across RenderForTest
        app.DispatchMouseForTest(new MouseEventArgs(MouseButton.RELEASE, KeyModifiers.NONE, new Point2D(targetX, targetY), false, true));
        Assert.True(app.ViewIsDirty);
        Assert.True(app.State.LigaturesButton.IsHovered.AsT);

        app.RenderForTest();
        Assert.True(app.State.LigaturesButton.IsHovered.AsT);
        Assert.False(app.ViewIsDirty);

        // Moving away clears hover and marks dirty once
        app.DispatchMouseForTest(new MouseEventArgs(MouseButton.RELEASE, KeyModifiers.NONE, new Point2D(0, 1), false, true));
        Assert.True(app.ViewIsDirty);
        Assert.False(app.State.LigaturesButton.IsHovered.AsT);
    }

    [Fact]
    public void EditorApp_CtrlS_AndNoActiveFieldTabPaneSwitching_WorkReliably() {
        var dir        = Path.Combine(_tempDir, "shortcuts_tab_test");
        var recentFile = Path.Combine(_tempDir, "recent_shortcuts.json");
        FontProject.CreateNew(dir, "ShortcutFont");

        var app = new EditorApp(dir, recentFile);
        Assert.Same(app.State.ConfigNameInput, app.FocusedElement);

        // Ctrl+S while TextInput holds focus (both standard VK_S+Ctrl and raw '\u0013' XOFF control char)
        app.Project.MarkConfigDirty();
        Assert.True(app.Project.IsDirty);
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.S, KeyModifiers.LEFT_CTRL, '\u0013'));
        Assert.False(app.Project.IsDirty);
        Assert.Contains("Saved font project", app.State.StatusMessage, StringComparison.Ordinal);

        app.Project.MarkConfigDirty();
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.NONE, KeyModifiers.NONE, '\u0013'));
        Assert.False(app.Project.IsDirty);

        // Glyph Map: Escape deactivates field (FocusedElement == null), then Tab toggles Left <-> Right pane
        app.State.ActiveTab = EditorTab.GLYPH_MAP;
        app.RebuildUiForTest();
        Assert.False(app.State.MapConfigPaneFocused);
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.ESCAPE, KeyModifiers.NONE, '\e'));
        Assert.Null(app.FocusedElement);

        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.TAB, KeyModifiers.NONE, '\t'));
        Assert.True(app.State.MapConfigPaneFocused);
        Assert.Null(app.FocusedElement);

        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.TAB, KeyModifiers.NONE, '\t'));
        Assert.False(app.State.MapConfigPaneFocused);

        // Styles DropdownButton in GlyphMap IDENTITY aligns with Type button (both start at col1 + 1 after 18-col label + 1 pad)
        using (var mapCanvas = new NKCharCanvas(120, 32)) {
            var mapHit = new HitMap();
            mapHit.Clear();
            GlyphMapView.Build(app.State, () => { }).Render(new RenderContext(mapCanvas, mapHit), new Size2D(120, 28));
            mapHit.Commit();
            var typeRow   = ReadCanvasRow(mapCanvas, 2, 120);
            var stylesRow = ReadCanvasRow(mapCanvas, 5, 120);
            Assert.Equal(typeRow.IndexOf("Component", StringComparison.Ordinal), stylesRow.IndexOf("None", StringComparison.Ordinal));
        }

        // Glyph Editor: Escape deactivates field, then Tab switches Canvas <-> FileTree pane cleanly
        app.State.ActiveTab = EditorTab.GLYPH_EDITOR;
        app.RebuildUiForTest();
        Assert.True(app.State.EditorCanvasPaneFocused);
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.ESCAPE, KeyModifiers.NONE, '\e'));
        Assert.Null(app.FocusedElement);

        // Pressing Enter when unfocused in Right Pane focuses right-pane fields cleanly
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.ENTER, KeyModifiers.NONE, '\r'));
        Assert.NotNull(app.FocusedElement);
        Assert.True(app.State.EditorCanvasPaneFocused);

        // Escape again -> Tab to Left Pane unfocused -> Enter focuses left-pane controls cleanly
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.ESCAPE, KeyModifiers.NONE, '\e'));
        Assert.Null(app.FocusedElement);

        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.TAB, KeyModifiers.NONE, '\t'));
        Assert.False(app.State.EditorCanvasPaneFocused);
        Assert.Null(app.FocusedElement);

        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.ENTER, KeyModifiers.NONE, '\r'));
        Assert.NotNull(app.FocusedElement);
        Assert.False(app.State.EditorCanvasPaneFocused);

        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.ESCAPE, KeyModifiers.NONE, '\e'));
        app.DispatchKeyForTest(new KeyEventArgs(KeyCode.TAB,    KeyModifiers.NONE, '\t'));
        Assert.True(app.State.EditorCanvasPaneFocused);
    }

    [Fact]
    public void BuildRuntimeFont_AndModals_SupportAutoCompoundAndCentering() {
        // 1. Dummy-like Compound & AutoCompound support in BuildRuntimeFont (ě, á, š, ů)
        var dir  = Path.Combine(_tempDir, "autocompound_preview");
        var proj = FontProject.CreateNew(dir, "CompoundPreview");
        proj.Glyphs.Clear();
        proj.Files.Clear();
        proj.AlignPointMarkers = "+";

        var baseE   = new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Symbol = "e", FilePath      = "e.nkg", Lines      = ["+###", " ###"] };
        var baseA   = new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Symbol = "a", FilePath      = "a.nkg", Lines      = ["+## ", "####"] };
        var baseS   = new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Symbol = "s", FilePath      = "s.nkg", Lines      = ["+###", "### "] };
        var baseU   = new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Symbol = "u", FilePath      = "u.nkg", Lines      = ["+# #", " ###"] };
        var dGrave  = new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Id     = "grave", FilePath  = "grave.nkg", Lines  = ["+v"] };
        var dAccent = new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Id     = "accent", FilePath = "accent.nkg", Lines = ["+/"] };
        var dCircle = new GlyphItem { Type = GlyphDefinitionType.COMPONENT, Id     = "circle", FilePath = "circle.nkg", Lines = ["+o"] };

        var autoGrave = new GlyphItem {
            Type            = GlyphDefinitionType.AUTO_COMPOUND,
            Symbol          = "ˇ",
            Base            = "grave",
            IsBaseMain      = false,
            Align           = "top",
            ApplicableChars = "eEsS"
        };

        var autoAccent = new GlyphItem {
            Type             = GlyphDefinitionType.AUTO_COMPOUND,
            Symbol           = "´",
            Base             = "accent",
            IsBaseMain       = false,
            Align            = "top",
            ApplicableGroups = "basic-vowels"
        };

        var cpdU = new GlyphItem {
            Type      = GlyphDefinitionType.COMPOUND,
            Symbol    = "ů",
            Main      = "u",
            Secondary = "circle"
        };

        proj.Glyphs.AddRange([baseE, baseA, baseS, baseU, dGrave, dAccent, dCircle, autoGrave, autoAccent, cpdU]);
        proj.Save();

        var runtime = proj.BuildRuntimeFont();
        Assert.NotNull(runtime);
        Assert.True(runtime.Glyphs.ContainsKey(NKGlyphSymbol.Simple('ě')));
        Assert.True(runtime.Glyphs.ContainsKey(NKGlyphSymbol.Simple('á')));
        Assert.True(runtime.Glyphs.ContainsKey(NKGlyphSymbol.Simple('š')));
        Assert.True(runtime.Glyphs.ContainsKey(NKGlyphSymbol.Simple('ů')));

        // 2. New, Open, Save As popups are symmetrically centered inside the Popup overlay
        var recentFile = Path.Combine(_tempDir, "recent_modals_center.json");
        var app        = new EditorApp(dir, recentFile);

        foreach (var modalType in new[] { ModalDialogType.NEW_PROJECT, ModalDialogType.OPEN_PROJECT, ModalDialogType.SAVE_AS }) {
            app.State.Modal = modalType;
            app.RebuildUiForTest();

            using var canvas  = new NKCharCanvas(100, 30);
            var       hitMap  = new HitMap();
            var       context = new RenderContext(canvas, hitMap);
            hitMap.Clear();

            var viewRoot = ModalsView.BuildModal(app.State, () => { }, () => { });
            Assert.NotNull(viewRoot);

            var popup = new Popup(new Text(new AnsiString("")), viewRoot, true, dimBackground: false);
            popup.Render(context, new Size2D(100, 30));

            // 80% of 100 = 80 cols -> top border spans x = 10..89 (equal 10-cell left & right margins)
            var topBorderRow = -1;

            for (var y = 0; y < 30; y++)
                if (canvas.Data[10, y].Char == '┌' && canvas.Data[89, y].Char == '┐') {
                    topBorderRow = y;

                    break;
                }

            Assert.True(topBorderRow >= 0, $"Expected centered top border [10..89] for {modalType}");
        }
    }

    [Fact]
    public void AllFontConfigs_RoundTrip_BuildRuntimeFont_AndConfigViewWork() {
        var dir        = Path.Combine(_tempDir, "all_configs_test");
        var recentFile = Path.Combine(_tempDir, "recent_all_configs.json");
        var proj       = FontProject.CreateNew(dir, "AllConfigs");

        proj.Author                   = "Tester";
        proj.LicenseType              = "MIT";
        proj.LicenseFile              = "LICENSE";
        proj.Ligatures                = false;
        proj.Leading                  = 4;
        proj.LetterSpacing            = 2;
        proj.IsMonospace              = true;
        proj.LetterWidth              = 6;
        proj.LetterHeight             = 5;
        proj.AlignToGrid              = true;
        proj.MonoWordSpacing          = 9;
        proj.AlignPointMarkers        = "+*";
        proj.Mask                     = "custom-bckg: '.'";
        proj.DefaultAlign             = "top";
        proj.DefaultAlignPointReplace = "bckg";
        proj.Save();

        // Reload cleanly via FontProject.Load and verify Config.xml preserves every field
        var reloaded = FontProject.Load(dir);
        Assert.Equal("Tester",  reloaded.Author);
        Assert.Equal("MIT",     reloaded.LicenseType);
        Assert.Equal("LICENSE", reloaded.LicenseFile);
        Assert.False(reloaded.Ligatures);
        Assert.Equal(4, reloaded.Leading);
        Assert.Equal(2, reloaded.LetterSpacing);
        Assert.True(reloaded.IsMonospace);
        Assert.Equal(6, reloaded.LetterWidth);
        Assert.Equal(5, reloaded.LetterHeight);
        Assert.True(reloaded.AlignToGrid);
        Assert.Equal(9,                  reloaded.MonoWordSpacing);
        Assert.Equal("+*",               reloaded.AlignPointMarkers);
        Assert.Equal("custom-bckg: '.'", reloaded.Mask);
        Assert.Equal("top",              reloaded.DefaultAlign);
        Assert.Equal("bckg",             reloaded.DefaultAlignPointReplace);

        // BuildRuntimeFont respects AlignToGrid, MonoWordSpacing, and Defaults
        var built = reloaded.BuildRuntimeFont();
        Assert.NotNull(built);
        Assert.Equal(9, built.Info.WordSpacing);
        Assert.True(built.Info.FontPropoInfo.AsMono.AlignToGrid);

        // ConfigView renders all controls cleanly in Monospace mode and EditorState syncs them
        var app = new EditorApp(dir, recentFile);

        using (var canvas = new NKCharCanvas(120, 32)) {
            ConfigView.Build(app.State).Render(new RenderContext(canvas), new Size2D(120, 32));
            var block = ReadCanvasBlock(canvas, 0, 32, 120);
            Assert.Contains("Align To Grid:", block, StringComparison.Ordinal);
            Assert.Contains("Default Align:", block, StringComparison.Ordinal);
            Assert.Contains("Align Replace:", block, StringComparison.Ordinal);
            Assert.Contains("[Custom]",       block, StringComparison.Ordinal);
        }

        // Toggle AlignToGrid, MonoWordSpacing -> Auto, and DefaultAlign via buttons
        var enter = new KeyEventArgs(KeyCode.ENTER, KeyModifiers.NONE, '\r');

        app.State.AlignToGridButton.HandleKey(enter);
        Assert.False(app.Project.AlignToGrid);

        app.State.MonoWordSpacingModeButton.HandleKey(enter);
        Assert.Null(app.Project.MonoWordSpacing);

        app.State.DefaultAlignDirectionButton.HandleKey(enter);
        Assert.Equal("left", app.Project.DefaultAlign);

        app.State.DefaultAlignReplaceModeButton.HandleKey(enter);
        Assert.Equal("none", app.Project.DefaultAlignPointReplace);
    }
}