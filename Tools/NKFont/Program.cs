// NeoKolors
// Copyright (c) 2026 KryKom

using System.CommandLine;
using System.Globalization;
using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Extensions;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;
using NeoKolors.Tui.Fonts;
using NeoKolors.Tui.Fonts.Assets;
using NeoKolors.Tui.Widgets;
using static System.Text.Encoding;
using static NeoKolors.Tui.Core.HorizontalAlign;
using NKTableStyle = NeoKolors.Tui.Core.NKTableStyle;

namespace NeoKolors.Tools.NKFont;

internal static class Program {

    private static readonly string FONTS_STORAGE_DIR = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "NeoKolors",
        "NKFont",
        "Fonts"
    );

    static Program() {
        var installDir = AppContext.BaseDirectory;

        if (!Directory.Exists(installDir))
            Directory.CreateDirectory(installDir);

        var logsDir = Path.Combine(installDir, "logs");

        if (!Directory.Exists(logsDir))
            Directory.CreateDirectory(logsDir);

        if (!Directory.Exists(FONTS_STORAGE_DIR))
            Directory.CreateDirectory(FONTS_STORAGE_DIR);

        NKDebug.SetFileLogging(LogFileConfig.NewDatetime($"{logsDir}/{{0}}.log"));
    }

    private static int Main(string[] args) {
        // Support UTF-8 encoding for smooth unicode characters
        System.Console.OutputEncoding = UTF8;

        // Force-load and register built-in fonts
        AssetsProvider.RegisterFonts();

        // 1. compile command
        var xmlPathArg = new Argument<string>("xml-path") {
            Description = "The path to the XML font folder or zip file."
        };

        var outputNkfArg = new Argument<string>("output-nkf") {
            Description =
                "The path to save the compiled binary font (.nkf). If omitted," +
                " saves using the font's internal name in the current directory.",
            Arity = ArgumentArity.ZeroOrOne
        };

        var compileCommand = new Command(
            "compile",
            "Compile an XML font definition (directory or zip) into a compiled binary .nkf font."
        );

        compileCommand.Arguments.Add(xmlPathArg);
        compileCommand.Arguments.Add(outputNkfArg);

        compileCommand.SetAction(
            parseResult => {
                var xmlPath   = parseResult.GetValue(xmlPathArg) ?? string.Empty;
                var outputNkf = parseResult.GetValue(outputNkfArg);

                return HandleCompile(xmlPath, outputNkf);
            }
        );

        // 2. preview command
        var fontArg = new Argument<string>("font") {
            Description = "A built-in font name, compiled .nkf file, or raw XML font folder/zip."
        };

        var textArg = new Argument<string[]>("text") {
            Description = "The text to preview."
        };

        var halignOption = new Option<HorizontalAlign>("--horizontal-align", "--halign", "-a") {
            Description         = "Horizontal alignment of rendered text (Left, Center, Right).",
            DefaultValueFactory = _ => LEFT
        };

        var valignOption = new Option<VerticalAlign>("--vertical-align", "--valign") {
            Description         = "Vertical alignment of rendered text (Top, Center, Bottom).",
            DefaultValueFactory = _ => VerticalAlign.TOP
        };

        var overflowOption = new Option<bool>("--overflow") {
            Description         = "Allow text to overflow outside bounds instead of clipping.",
            DefaultValueFactory = _ => false
        };

        var justifyOption = new Option<bool>("--justify", "--justify-text", "-j") {
            Description         = "Justify text within the available width.",
            DefaultValueFactory = _ => false
        };

        var wordWrapOption = new Option<WordWrapType>("--word-wrap", "--wrap") {
            Description         = "Word wrap behavior (None, Hard, Word).",
            DefaultValueFactory = _ => WordWrapType.WORD
        };

        var widthOption = new Option<int?>("--width", "-w") {
            Description = "Explicit bounding box width in characters."
        };

        var heightOption = new Option<int?>("--height", "-H") {
            Description = "Explicit bounding box height in rows."
        };

        var colorOption = new Option<string?>("--color", "--coloring", "-c") {
            Description = "Foreground color for rendering (e.g. Red, #FF0000)."
        };

        var hgradOption = new Option<string?>("--hgrad") {
            Description = "Horizontal gradient color stops, comma-separated (e.g. Red,Blue or #FF0000,#00FF00)."
        };

        var vgradOption = new Option<string?>("--vgrad") {
            Description = "Vertical gradient color stops, comma-separated (e.g. Red,Blue or #FF0000,#00FF00)."
        };

        var letterSpacingOption = new Option<int?>("--letter-spacing") {
            Description = "Letter spacing adjustment in characters."
        };

        var wordSpacingOption = new Option<int?>("--word-spacing") {
            Description = "Word spacing adjustment in characters."
        };

        var leadingOption = new Option<int?>("--leading", "--line-spacing") {
            Description = "Line spacing / leading in rows."
        };

        var ligaturesOption = new Option<bool?>("--ligatures") {
            Description = "Enable or disable font ligatures."
        };

        var proportionsOption = new Option<string?>("--proportions") {
            Description = "Font proportions mode: monospaced (mono), variable (var), or kerning."
        };

        var previewCommand = new Command("preview", "Display/render the given string using a specified font.");
        previewCommand.Arguments.Add(fontArg);
        previewCommand.Arguments.Add(textArg);
        previewCommand.Options.Add(halignOption);
        previewCommand.Options.Add(valignOption);
        previewCommand.Options.Add(overflowOption);
        previewCommand.Options.Add(justifyOption);
        previewCommand.Options.Add(wordWrapOption);
        previewCommand.Options.Add(widthOption);
        previewCommand.Options.Add(heightOption);
        previewCommand.Options.Add(colorOption);
        previewCommand.Options.Add(hgradOption);
        previewCommand.Options.Add(vgradOption);
        previewCommand.Options.Add(letterSpacingOption);
        previewCommand.Options.Add(wordSpacingOption);
        previewCommand.Options.Add(leadingOption);
        previewCommand.Options.Add(ligaturesOption);
        previewCommand.Options.Add(proportionsOption);

        previewCommand.SetAction(
            parseResult => {
                var font      = parseResult.GetValue(fontArg) ?? string.Empty;
                var textParts = parseResult.GetValue(textArg) ?? [];
                var text      = string.Join(" ", textParts);

                var displayOpts = new DisplayOptions(
                    parseResult.GetValue(halignOption),
                    parseResult.GetValue(valignOption),
                    parseResult.GetValue(overflowOption),
                    parseResult.GetValue(justifyOption),
                    parseResult.GetValue(wordWrapOption),
                    parseResult.GetValue(widthOption),
                    parseResult.GetValue(heightOption),
                    parseResult.GetValue(colorOption),
                    parseResult.GetValue(hgradOption),
                    parseResult.GetValue(vgradOption),
                    parseResult.GetValue(letterSpacingOption),
                    parseResult.GetValue(wordSpacingOption),
                    parseResult.GetValue(leadingOption),
                    parseResult.GetValue(ligaturesOption),
                    parseResult.GetValue(proportionsOption)
                );

                HandleDisplay(font, text, displayOpts);
            }
        );

        // 3. create command
        var outputDirArg = new Argument<string>("output-dir") {
            Description = "The output directory where the new XML definition will be created."
        };

        var fontNameArg = new Argument<string>("font-name") {
            Description = "The internal name of the font. If omitted, defaults to the name of the folder.",
            Arity       = ArgumentArity.ZeroOrOne
        };

        var allAsciiOption = new Option<bool>("--all-ascii") {
            Description = "Add all printable ASCII characters to the blank font structure."
        };

        var forceNewOption = new Option<bool>("--force") {
            Description = "Force creation of a new font definition, even if one already exists."
        };

        allAsciiOption.Aliases.Add("-a");
        forceNewOption.Aliases.Add("-f");

        var newCommand = new Command("new", "Create a new blank XML nkfont definition folder structure.");
        newCommand.Arguments.Add(outputDirArg);
        newCommand.Arguments.Add(fontNameArg);
        newCommand.Options.Add(allAsciiOption);
        newCommand.Options.Add(forceNewOption);

        newCommand.SetAction(
            parseResult => {
                var outputDir = parseResult.GetValue(outputDirArg) ?? string.Empty;
                var fontName  = parseResult.GetValue(fontNameArg);
                var allAscii  = parseResult.GetValue(allAsciiOption);
                var forceNew  = parseResult.GetValue(forceNewOption);
                HandleNew(outputDir, fontName, allAscii, forceNew);
            }
        );

        // 4. list command
        var listCommand = new Command("list", "List all available built-in fonts.");
        listCommand.SetAction(_ => { HandleList(); });

        // 5. inspect font command
        var inspectFontArg = new Argument<string>("font") {
            Description = "A built-in font name, compiled .nkf file, or raw XML font folder/zip."
        };

        var inspectFontOnlyMetaSwitch = new Option<bool>("--only-meta", "-m", "--skip-glyphs") {
            Description = "Only list font metadata."
        };

        var inspectFontOnlyGlyphsSwitch = new Option<bool>("--only-glyphs", "-g", "--skip-meta") {
            Description = "Only list font glyphs."
        };

        var inspectFontCommand = new Command("inspect-font", "List all glyphs contained inside a specified font.");
        inspectFontCommand.Arguments.Add(inspectFontArg);
        inspectFontCommand.Add(inspectFontOnlyMetaSwitch);
        inspectFontCommand.Add(inspectFontOnlyGlyphsSwitch);

        inspectFontCommand.Aliases.Add("font");

        inspectFontCommand.Validators.Add(
            result => {
                if (result.GetValue(inspectFontOnlyMetaSwitch) && result.GetValue(inspectFontOnlyGlyphsSwitch))
                    result.AddError("Cannot specify both --only-meta and --only-glyphs.");
            }
        );

        inspectFontCommand.SetAction(
            parseResult => {
                var font       = parseResult.GetValue(inspectFontArg) ?? string.Empty;
                var skipMeta   = parseResult.GetValue(inspectFontOnlyGlyphsSwitch);
                var skipGlyphs = parseResult.GetValue(inspectFontOnlyMetaSwitch);
                HandleInspectFont(font, skipMeta, skipGlyphs);
            }
        );

        // 6. inspect glyph command
        var inspectGlyphArg = new Argument<string>("glyph") {
            Description = "The character or string ligature representation of the glyph to inspect."
        };

        var inspectGlyphOnlyMetaSwitch = new Option<bool>("--only-meta", "-m", "--skip-glyph") {
            Description = "Only list glyph metadata."
        };

        var inspectGlyphOnlyGlyphSwitch = new Option<bool>("--only-glyph", "-g", "--skip-meta") {
            Description = "Only show glyph."
        };

        var inspectGlyphCommand = new Command("inspect-glyph", "Inspect a single glyph within a font, showing its properties and rendering it visually.");
        inspectGlyphCommand.Arguments.Add(inspectFontArg);
        inspectGlyphCommand.Arguments.Add(inspectGlyphArg);
        inspectGlyphCommand.Options.Add(inspectGlyphOnlyMetaSwitch);
        inspectGlyphCommand.Options.Add(inspectGlyphOnlyGlyphSwitch);

        inspectGlyphCommand.Aliases.Add("glyph");

        inspectGlyphCommand.Validators.Add(
            result => {
                if (result.GetValue(inspectGlyphOnlyGlyphSwitch) && result.GetValue(inspectGlyphOnlyMetaSwitch))
                    result.AddError("Cannot use --only-glyph and --only-meta together.");
            }
        );

        inspectGlyphCommand.SetAction(
            parseResult => {
                var font      = parseResult.GetValue(inspectFontArg)  ?? string.Empty;
                var glyph     = parseResult.GetValue(inspectGlyphArg) ?? string.Empty;
                var skipMeta  = parseResult.GetValue(inspectGlyphOnlyGlyphSwitch);
                var skipGlyph = parseResult.GetValue(inspectGlyphOnlyMetaSwitch);
                HandleInspectGlyph(font, glyph, skipMeta, skipGlyph);
            }
        );

        // 7. add command
        var addPathArg = new Argument<string>("font-path") {
            Description = "The path to the .flf or .nkf font file to add."
        };

        var installCommand = new Command("install", "Add a font file to the tools internal storage.");
        installCommand.Arguments.Add(addPathArg);
        installCommand.Aliases.Add("add");

        installCommand.SetAction(
            parseResult => {
                var fontPath = parseResult.GetValue(addPathArg) ?? string.Empty;
                HandleAdd(fontPath);
            }
        );

        // 8. remove command
        var removeNameArg = new Argument<string>("font-name") {
            Description = "The name of the font to remove from internal storage."
        };

        var uninstall = new Command("uninstall", "Remove a font from the tools internal storage.");
        uninstall.Arguments.Add(removeNameArg);
        uninstall.Aliases.Add("remove");

        uninstall.SetAction(
            parseResult => {
                var fontName = parseResult.GetValue(removeNameArg) ?? string.Empty;
                HandleRemove(fontName);
            }
        );

        // 9. clean-logs command
        var cleanLogsCommand = new Command("clean-logs", "Clean all log files generated by the nkfont tool.");

        cleanLogsCommand.SetAction(
            _ => {
                HandleCleanLogs();
            }
        );

        // 10. edit command
        var editPathArg = new Argument<string>("path") {
            Description = "The path to the font folder or XML definition to edit. Defaults to current directory.",
            Arity       = ArgumentArity.ZeroOrOne
        };

        var editCommand = new Command("edit", "Open the interactive TUI editor for editing nkfont definitions.");
        editCommand.Arguments.Add(editPathArg);

        editCommand.SetAction(
            parseResult => {
                var path = parseResult.GetValue(editPathArg) ?? Directory.GetCurrentDirectory();
                NKFontEditor.Start(path);
            }
        );

        // Add commands to root
        var rootCommand = new RootCommand("NeoKolors NKFont CLI Tool - Manage, compile, display, and create TUI fonts.");
        rootCommand.Subcommands.Add(compileCommand);
        rootCommand.Subcommands.Add(previewCommand);
        rootCommand.Subcommands.Add(newCommand);
        rootCommand.Subcommands.Add(listCommand);
        rootCommand.Subcommands.Add(inspectFontCommand);
        rootCommand.Subcommands.Add(inspectGlyphCommand);
        rootCommand.Subcommands.Add(installCommand);
        rootCommand.Subcommands.Add(uninstall);
        rootCommand.Subcommands.Add(cleanLogsCommand);
        rootCommand.Subcommands.Add(editCommand);

        // Invoke parsing and return the exit code
        return rootCommand.Parse(args).Invoke();
    }

    private static int HandleCompile(string xmlPath, string? outputNkf) {
        var fullXmlPath = Path.GetFullPath(xmlPath);

        if (!Directory.Exists(fullXmlPath) && !File.Exists(fullXmlPath)) {
            PrintError($"Source path '{fullXmlPath}' does not exist.");

            return 1;
        }

        NKFontDeserializationResult? result = null;
        var                          saved  = false;

        NKWidgets.Status(
            $"Reading and parsing XML font definition from '{Path.GetFileName(fullXmlPath)}'...",
            ctx => {
                result = NKFontSerializer.TryDeserializeXml(fullXmlPath);

                if (!result.Success || result.Font == null) {
                    var errCount = result.Errors.Count;

                    ctx.Fail(
                        errCount > 0
                            ? $"Failed to compile XML font ({errCount} error(s))."
                            : "Failed to load/compile XML font definition."
                    );

                    return;
                }

                var    font = result.Font;
                string outputPath;

                if (!string.IsNullOrEmpty(outputNkf)) {
                    outputPath = Path.GetFullPath(outputNkf);
                }
                else {
                    var safeName = string.Join("_", font.Name.Split(Path.GetInvalidFileNameChars()));
                    outputPath = Path.Combine(Directory.GetCurrentDirectory(), $"{safeName}.nkf");
                }

                ctx.Status = $"Serializing compiled font '{font.Name}' to '{Path.GetFileName(outputPath)}'...";

                try {
                    NKFontSerializer.SerializeBinary(font, outputPath);
                    saved = true;
                    ctx.Success($"Successfully compiled font '{font.Name}' ({font.Glyphs.Count} glyphs) to '{outputPath}'!");
                }
                catch (Exception ex) {
                    ctx.Fail($"Failed to save compiled font '{outputPath}': {ex.Message}");
                }
            },
            SpinnerStyle.Ascii
        );

        if (result == null)
            return 1;

        foreach (var warning in result.Warnings)
            PrintWarning($"  [WARN] {warning}");

        if (!result.Success || result.Font == null) {
            if (result.Errors.Count == 0)
                PrintError("  [ERROR] Font compilation failed with no specific error details.");
            else
                foreach (var error in result.Errors)
                    PrintError($"  [ERROR] {error}");

            return 1;
        }

        return saved ? 0 : 1;
    }

    private record DisplayOptions(
        HorizontalAlign HorizontalAlign,
        VerticalAlign   VerticalAlign,
        bool            Overflow,
        bool            Justify,
        WordWrapType    WordWrap,
        int?            Width,
        int?            Height,
        string?         Color,
        string?         HGrad,
        string?         VGrad,
        int?            LetterSpacing,
        int?            WordSpacing,
        int?            Leading,
        bool?           Ligatures,
        string?         Proportions
    );

    private static void HandleDisplay(string fontKey, string text, DisplayOptions options) {
        var font = LoadFont(fontKey);

        if (font == null) {
            PrintError($"Could not load font '{fontKey}'.");

            return;
        }

        text = text.Unescape();

        if (!AnsiString.TryParse(text, out var ansiString)) {
            PrintError($"Could not parse text '{text}'.");

            return;
        }

        IColoringStrategy? coloringStrategy = null;

        if (!string.IsNullOrEmpty(options.HGrad)) {
            var colors = ParseColorList(options.HGrad);

            if (colors == null || colors.Length == 0)
                return;

            coloringStrategy = ColoringStrategies.HGrad(colors);
        }
        else if (!string.IsNullOrEmpty(options.VGrad)) {
            var colors = ParseColorList(options.VGrad);

            if (colors == null || colors.Length == 0)
                return;

            coloringStrategy = ColoringStrategies.VGrad(colors);
        }
        else if (!string.IsNullOrEmpty(options.Color)) {
            if (NKColor.TryParse(options.Color, CultureInfo.CurrentCulture, out var col)) {
                coloringStrategy = ColoringStrategies.Solid(col);
            }
            else {
                PrintError($"Could not parse color '{options.Color}'.");

                return;
            }
        }

        FontProportionsInfo? proportionsInfo = null;

        if (!string.IsNullOrEmpty(options.Proportions)) {
            var propLower = options.Proportions.Trim().ToLowerInvariant();

            switch (propLower) {
                case "mono" or "monospaced":
                    if (font is Tui.Fonts.NKFont nkf && nkf.Info.ProportionType.GetIsMonospaced())
                        proportionsInfo = nkf.Info.FontPropoInfo;
                    else
                        proportionsInfo = new FontProportionsInfo(new NKFontMonospacedConfig(1, 1, false));

                    break;
                case "var" or "variable": proportionsInfo = new FontProportionsInfo(new NKFontVariableConfig(false)); break;
                case "kerning":           proportionsInfo = new FontProportionsInfo(new NKFontVariableConfig(true)); break;
                default:
                    PrintError($"Unknown proportions '{options.Proportions}'. Supported values: monospaced (mono), variable (var), kerning.");

                    return;
            }
        }

        FontSpacingInfo? spacingInfo = null;

        if (options.LetterSpacing != null || options.WordSpacing != null || options.Leading != null || options.Ligatures != null) {
            var baseSpacing = font is Tui.Fonts.NKFont nkf
                ? new FontSpacingInfo(
                    nkf.Info.Ligatures,
                    nkf.Info.Leading,
                    nkf.Info.LetterSpacing,
                    nkf.Info.WordSpacing
                )
                : new FontSpacingInfo();

            spacingInfo = new FontSpacingInfo(
                options.Ligatures     ?? baseSpacing.Ligatures,
                options.Leading       ?? baseSpacing.Leading,
                options.LetterSpacing ?? baseSpacing.LetterSpacing,
                options.WordSpacing   ?? baseSpacing.WordSpacing
            );
        }

        var renderingOptions = new TextRenderingOptions(
            options.HorizontalAlign,
            options.VerticalAlign,
            options.Overflow,
            options.Justify,
            options.WordWrap,
            coloringStrategy,
            proportionsInfo,
            spacingInfo
        );

        var maxWindowWidth     = Math.Max(20, NKConsole.WindowSize.X - 1);
        var effectiveWrapWidth = options.Width ?? maxWindowWidth;

        var measuredSize = options.WordWrap == WordWrapType.NONE
            ? font.GetSize(ansiString, renderingOptions)
            : font.GetSize(ansiString, renderingOptions, effectiveWrapWidth);

        if (measuredSize.X == 0 || measuredSize.Y == 0) {
            NKConsole.WriteLine("Warning: Rendered text has zero width or height.", ConsoleColor.Yellow);

            return;
        }

        int boundsWidth;
        int canvasWidth;

        if (options.Width != null) {
            boundsWidth = options.Width.Value;
            canvasWidth = options.Overflow ? Math.Max(boundsWidth, measuredSize.X) : boundsWidth;
        }
        else if (options.HorizontalAlign != LEFT || options.Justify) {
            boundsWidth = maxWindowWidth;
            canvasWidth = maxWindowWidth;
        }
        else {
            boundsWidth = measuredSize.X;
            canvasWidth = measuredSize.X;
        }

        int boundsHeight;
        int canvasHeight;

        if (options.Height != null) {
            boundsHeight = options.Height.Value;
            canvasHeight = options.Overflow ? Math.Max(boundsHeight, measuredSize.Y) : boundsHeight;
        }
        else {
            boundsHeight = measuredSize.Y;
            canvasHeight = measuredSize.Y;
        }

        boundsWidth  = Math.Max(1, boundsWidth);
        boundsHeight = Math.Max(1, boundsHeight);
        canvasWidth  = Math.Max(1, canvasWidth);
        canvasHeight = Math.Max(1, canvasHeight);

        var bounds = new Rect2D(0, 0, boundsWidth, boundsHeight);

        using var canvas = new NKCharCanvas(canvasWidth, canvasHeight);
        font.DrawString(ansiString, canvas, bounds, renderingOptions);

        NKConsole.WriteLine();
        NKConsole.WriteLine($"Text size: {measuredSize} | Font: {font.Name}", ConsoleColor.Yellow);
        NKConsole.WriteLine();

        // var displayCard = new Border(
        //     element: new CanvasElement(canvas),
        //     style: NKBorderStyle.GetNormal()
        // );

        NKWidgets.Render(new CanvasElement(canvas));
        NKConsole.WriteLine();
    }

    private sealed class CanvasElement(ICharCanvas canvas) : IElement {
        public Size2D Measure(LayoutContext context) => canvas.Size;

        public void Render(RenderContext context, Size2D parent) {
            context.Canvas.Draw(canvas, context.Origin.X, context.Origin.Y, context.ZIndex);
        }
    }

    private static NKColor[]? ParseColorList(string input) {
        var parts = input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length == 0) {
            PrintError("Gradient color list cannot be empty.");

            return null;
        }

        var colors = new List<NKColor>(parts.Length);

        foreach (var part in parts)
            if (NKColor.TryParse(part, CultureInfo.CurrentCulture, out var c)) {
                colors.Add(c);
            }
            else {
                PrintError($"Could not parse color '{part}'.");

                return null;
            }

        return [.. colors];
    }

    private static void HandleNew(string outputDir, string? fontName, bool allAscii = false, bool forceNew = false) {
        var fullOutputDir = Path.GetFullPath(outputDir);

        if (string.IsNullOrWhiteSpace(fontName))
            fontName = Path.GetFileName(fullOutputDir.TrimEnd('/', '\\'));

        if (string.IsNullOrWhiteSpace(fontName))
            fontName = "NewFont";

        if (!forceNew                       &&
            Directory.Exists(fullOutputDir) &&
            Directory.EnumerateFileSystemEntries(fullOutputDir).Any()
        ) {
            PrintWarning("This action could overwrite existing files in directory.");
            NKConsole.Write("Want to continue? [Y/n]: ");
            var res = NKConsole.ReadBool(BoolStrings.Y_N);

            if (!res) {
                PrintError($"Directory '{fullOutputDir}' is not empty. Please specify a new or empty directory.");

                return;
            }
        }

        try {
            if (allAscii)
                NKWidgets.Status(
                    $"Creating blank XML font definition for '{fontName}'...",
                    ctx => {
                        NKWidgets.Progress(
                            $"Scaffolding full ASCII font template for '{fontName}'...",
                            GenerateFiles,
                            bar => {
                                bar.Width           = 25;
                                bar.FilledStyle     = new NKStyle(NKConsoleColor.MAGENTA);
                                bar.UseSmoothBlocks = false;
                                bar.FilledChar      = '=';
                                bar.EmptyChar       = ' ';
                                bar.ShowPercentage  = true;
                            }
                        );

                        ctx.Success($"Successfully created full ASCII XML font definition '{fontName}' at '{fullOutputDir}'!");
                    }
                );
            else
                NKWidgets.Status(
                    $"Creating blank XML font definition for '{fontName}'...",
                    ctx => {
                        Directory.CreateDirectory(fullOutputDir);

                        var manifestContent = ReadTemplate("manifest.nkfont");
                        var configContent   = ReadTemplate("Config.xml").Replace("{FONT_NAME}", fontName);

                        Directory.CreateDirectory(Path.Combine(fullOutputDir, "lowercase"));
                        var mapContent  = ReadTemplate("Map.xml");
                        var aNkgContent = ReadTemplate("a.nkg");
                        File.WriteAllText(Path.Combine(fullOutputDir, "lowercase", "a.nkg"), aNkgContent, UTF8);

                        File.WriteAllText(Path.Combine(fullOutputDir, "manifest.nkfont"), manifestContent, UTF8);
                        File.WriteAllText(Path.Combine(fullOutputDir, "Config.xml"),      configContent,   UTF8);
                        File.WriteAllText(Path.Combine(fullOutputDir, "Map.xml"),         mapContent,      UTF8);

                        ctx.Success($"Successfully created blank XML font definition '{fontName}' at '{fullOutputDir}'!");
                    }
                );

            PrintInfo("\nYou can compile it using: nkfont compile <path-to-folder> <output-file.nkf>");
        }
        catch (Exception ex) {
            PrintError($"Failed to create template: {ex.Message}");
        }

        return;

        void GenerateFiles(ProgressContext pctx) {
            Directory.CreateDirectory(fullOutputDir);

            var manifestContent = ReadTemplate("manifest.nkfont");
            var configContent   = ReadTemplate("Config.xml").Replace("{FONT_NAME}", fontName);

            Directory.CreateDirectory(Path.Combine(fullOutputDir, "lowercase"));
            Directory.CreateDirectory(Path.Combine(fullOutputDir, "uppercase"));
            Directory.CreateDirectory(Path.Combine(fullOutputDir, "digits"));
            Directory.CreateDirectory(Path.Combine(fullOutputDir, "special"));

            var specialChars = new Dictionary<char, string> {
                { '!', "exclamation" }, { '"', "quote" }, { '#', "hash" }, { '$', "dollar" },
                { '%', "percent" }, { '&', "ampersand" }, { '\'', "apostrophe" }, { '(', "lparen" },
                { ')', "rparen" }, { '*', "asterisk" }, { '+', "plus" }, { ',', "comma" },
                { '-', "dash" }, { '.', "dot" }, { '/', "slash" }, { ':', "colon" },
                { ';', "semicolon" }, { '<', "lt" }, { '=', "equal" }, { '>', "gt" },
                { '?', "question" }, { '@', "at" }, { '[', "lbracket" }, { '\\', "backslash" },
                { ']', "rbracket" }, { '^', "caret" }, { '_', "underscore" }, { '`', "backtick" },
                { '{', "lbrace" }, { '|', "pipe" }, { '}', "rbrace" }, { '~', "tilde" }
            };

            var mapLines = new List<string> {
                "<FontMap xmlns=\"https://krykomdev.github.io/NeoKolors/Schemas/Fonts/v3/\">"
            };

            var totalCount = 26 + 26 + 10 + specialChars.Count;
            var current    = 0;

            for (var c = 'a'; c <= 'z'; c++) {
                File.WriteAllText(Path.Combine(fullOutputDir, "lowercase", $"{c}.nkg"), c.ToString(), UTF8);
                mapLines.Add($"    <Component Symbol=\"{c}\" File=\"lowercase/{c}.nkg\"/>");
                current++;
                pctx.Report(current / (double)totalCount, $"Generating lowercase/{c}.nkg...");
            }

            for (var c = 'A'; c <= 'Z'; c++) {
                File.WriteAllText(Path.Combine(fullOutputDir, "uppercase", $"{c}.nkg"), c.ToString(), UTF8);
                mapLines.Add($"    <Component Symbol=\"{c}\" File=\"uppercase/{c}.nkg\"/>");
                current++;
                pctx.Report(current / (double)totalCount, $"Generating uppercase/{c}.nkg...");
            }

            for (var c = '0'; c <= '9'; c++) {
                File.WriteAllText(Path.Combine(fullOutputDir, "digits", $"{c}.nkg"), c.ToString(), UTF8);
                mapLines.Add($"    <Component Symbol=\"{c}\" File=\"digits/{c}.nkg\"/>");
                current++;
                pctx.Report(current / (double)totalCount, $"Generating digits/{c}.nkg...");
            }

            foreach (var (symbol, name) in specialChars) {
                File.WriteAllText(Path.Combine(fullOutputDir, "special", $"{name}.nkg"), symbol.ToString(), UTF8);
                mapLines.Add($"    <Component Symbol=\"{GetXmlSymbol(symbol)}\" File=\"special/{name}.nkg\"/>");
                current++;
                pctx.Report(current / (double)totalCount, $"Generating special/{name}.nkg...");
            }

            mapLines.Add("</FontMap>");
            var mapContent = string.Join(Environment.NewLine, mapLines);

            File.WriteAllText(Path.Combine(fullOutputDir, "manifest.nkfont"), manifestContent, UTF8);
            File.WriteAllText(Path.Combine(fullOutputDir, "Config.xml"),      configContent,   UTF8);
            File.WriteAllText(Path.Combine(fullOutputDir, "Map.xml"),         mapContent,      UTF8);

            return;

            string GetXmlSymbol(char c) {
                return c switch {
                    '&'  => @"\x26",
                    '<'  => @"\x3c",
                    '>'  => @"\x3e",
                    '"'  => @"\x22",
                    '\\' => @"\\",
                    _    => c.ToString()
                };
            }
        }
    }

    private static string ReadTemplate(string name) {
        var       assembly     = System.Reflection.Assembly.GetExecutingAssembly();
        var       resourceName = $"NeoKolors.Tools.NKFont.Templates.{name}";
        using var stream       = assembly.GetManifestResourceStream(resourceName);

        if (stream == null)
            throw new FileNotFoundException($"Embedded template '{name}' not found. Resource attempted: {resourceName}");

        using var reader = new StreamReader(stream, UTF8);

        return reader.ReadToEnd();
    }

    private static void HandleList() {
        var fontRows = new List<(string Name, string Author, string License, string Type, string Source)>();

        // Collect built-in fonts
        foreach (var value in FontAtlas.Values) {
            var author  = "-";
            var license = "-";
            var type    = value.GetType().Name;

            if (value is Tui.Fonts.NKFont nkFont) {
                author  = nkFont.Info.Author      ?? "-";
                license = nkFont.Info.LicenseType ?? "-";
                type    = !string.IsNullOrEmpty(nkFont.Info.SourceFormat) ? nkFont.Info.SourceFormat : "NKFont";
            }

            fontRows.Add((value.Name, author, license, type, "Built-in"));
        }

        // Collect stored fonts
        if (Directory.Exists(FONTS_STORAGE_DIR)) {
            var files = Directory.EnumerateFiles(FONTS_STORAGE_DIR)
                .Where(f => f.EndsWith(".flf", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".nkf", StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var file in files) {
                var name    = Path.GetFileNameWithoutExtension(file);
                var ext     = Path.GetExtension(file).ToUpperInvariant();
                var author  = "-";
                var license = "-";
                var font    = LoadFromFile(file);

                if (font is Tui.Fonts.NKFont nkFont) {
                    author  = nkFont.Info.Author      ?? "-";
                    license = nkFont.Info.LicenseType ?? "-";
                }

                fontRows.Add((name, author, license, ext, "Stored"));
            }
        }

        if (fontRows.Count == 0) {
            NKConsole.WriteLine("No fonts available.\n", ConsoleColor.DarkGray);

            return;
        }

        var headers = new Text[] {
            new AnsiString("Name",    new NKStyle(NKConsoleColor.WHITE, styles: NKTextStyles.BOLD)),
            new AnsiString("Author",  new NKStyle(NKConsoleColor.WHITE, styles: NKTextStyles.BOLD)),
            new AnsiString("License", new NKStyle(NKConsoleColor.WHITE, styles: NKTextStyles.BOLD)),
            new AnsiString("Type",    new NKStyle(NKConsoleColor.WHITE, styles: NKTextStyles.BOLD)),
            new AnsiString("Origin",  new NKStyle(NKConsoleColor.WHITE, styles: NKTextStyles.BOLD))
        };

        var sorted = fontRows.OrderBy(x => x.Source, StringComparer.Ordinal).ThenBy(x => x.Name, StringComparer.Ordinal).ToList();
        var rows   = new IReadOnlyList<Text>[sorted.Count];

        for (var i = 0; i < sorted.Count; i++) {
            var r = sorted[i];

            rows[i] = [
                new AnsiString(r.Name,    new NKStyle(NKConsoleColor.MAGENTA, styles: NKTextStyles.BOLD)),
                new AnsiString(r.Author,  new NKStyle()),
                new AnsiString(r.License, new NKStyle()),
                new AnsiString(r.Type,    new NKStyle()),
                new AnsiString(r.Source,  new NKStyle())
            ];
        }

        var table = new Table(
            headers,
            rows,
            NKTableStyle.GetAscii(features: NKTableStyle.Features.HEADER_SEPARATOR),
            columnAlignments: [RIGHT, LEFT, LEFT, RIGHT, LEFT],
            cellPadding: new Spacing(0, 3),
            margin: new Spacing(1)
        );

        NKWidgets.Render(table);
    }

    private static void HandleInspectFont(string fontKey, bool skipMeta = false, bool skipGlyphs = false) {
        var font = LoadFont(fontKey);

        if (font == null) {
            PrintError($"Could not load font '{fontKey}'.");

            return;
        }

        if (font is not Tui.Fonts.NKFont nkFont) {
            PrintError($"Font '{fontKey}' of flags '{font.GetType().Name}' does not support glyph listing.");

            return;
        }

        if (skipMeta)
            goto glyphs;

        NKConsole.WriteLine();

        var detailTypeStyle = new NKStyle(NKConsoleColor.WHITE, styles: NKTextStyles.BOLD);

        var detailsRows = new List<IReadOnlyList<Text>> {
            new Text[] {
                new AnsiString("Name:", detailTypeStyle),
                nkFont.Name
            }
        };

        if (!string.IsNullOrEmpty(nkFont.Info.SourceFormat))
            detailsRows.Add(
                [
                    new AnsiString("Source Format:", detailTypeStyle),
                    nkFont.Info.SourceFormat
                ]
            );

        if (!string.IsNullOrEmpty(nkFont.Info.Author))
            detailsRows.Add(
                [
                    new AnsiString("Author:", detailTypeStyle),
                    nkFont.Info.Author
                ]
            );

        if (!string.IsNullOrEmpty(nkFont.Info.LicenseType))
            detailsRows.Add(
                [
                    new AnsiString("License:", detailTypeStyle),
                    nkFont.Info.LicenseType
                ]
            );

        if (!string.IsNullOrEmpty(nkFont.Info.LicenseFile))
            detailsRows.Add(
                [
                    new AnsiString("License File:", detailTypeStyle),
                    nkFont.Info.LicenseFile
                ]
            );

        foreach (var (k, v) in nkFont.Info.Metadata)
            detailsRows.Add(
                [
                    new AnsiString(k, detailTypeStyle),
                    v
                ]
            );

        detailsRows.AddRange(
            [
                [
                    new AnsiString("Proportions:", detailTypeStyle),
                    nkFont.Info.ProportionType.ToString()
                ],
                [
                    new AnsiString("Ligatures:", detailTypeStyle),
                    nkFont.Info.Ligatures ? "Yes" : "No"
                ],
                [
                    new AnsiString("Leading:", detailTypeStyle),
                    nkFont.Info.Leading.ToString()
                ],
                [
                    new AnsiString("Letter Spacing:", detailTypeStyle),
                    nkFont.Info.LetterSpacing.ToString()
                ],
                [
                    new AnsiString("Letter Spacing:", detailTypeStyle),
                    nkFont.Info.LetterSpacing.ToString()
                ],
                [
                    new AnsiString("Word Spacing:", detailTypeStyle),
                    nkFont.Info.WordSpacing.ToString()
                ],
                [
                    new AnsiString("Total Glyphs:", detailTypeStyle),
                    nkFont.Glyphs.Count.ToString()
                ]
            ]
        );

        var detailsTable = new Table(
            null,
            detailsRows,
            NKTableStyle.GetBorderless(),
            columnAlignments: [RIGHT, LEFT]
        );

        NKWidgets.Render(detailsTable);
        NKConsole.WriteLine();

        glyphs:

        if (skipGlyphs)
            return;

        var glyphHeaders = new Text[] {
            new AnsiString("Symbol",    new NKStyle(NKConsoleColor.WHITE, styles: NKTextStyles.BOLD)),
            new AnsiString("Type",      new NKStyle(NKConsoleColor.WHITE, styles: NKTextStyles.BOLD)),
            new AnsiString("  W x H  ", new NKStyle(NKConsoleColor.WHITE, styles: NKTextStyles.BOLD)),
            new AnsiString("Baseline",  new NKStyle(NKConsoleColor.WHITE, styles: NKTextStyles.BOLD)),
            new AnsiString("Styles",    new NKStyle(NKConsoleColor.WHITE, styles: NKTextStyles.BOLD))
        };

        var sortedGlyphs = nkFont.Glyphs
            .OrderBy(g => g.Key.IsLigature)
            .ThenBy(g => g.Key.IsSimple ? ((int)g.Key.SimpleSymbol).ToString("D5") : g.Key.LigatureSymbol, StringComparer.Ordinal)
            .ToList();

        var glyphRows = new IReadOnlyList<IElement>[sortedGlyphs.Count];

        for (var i = 0; i < sortedGlyphs.Count; i++) {
            var (symbol, glyph) = sortedGlyphs[i];
            var symStr    = symbol.IsSimple ? FormatSymbol(symbol.SimpleSymbol) : FormatLigature(symbol.LigatureSymbol);
            var typeStr   = symbol.IsSimple ? "Simple" : "Ligature";
            var baseStr   = glyph.BaselineOffset.ToString();
            var stylesStr = symbol.Styles.Styles == NKTextStyles.NONE ? "None" : symbol.Styles.Styles.ToString();

            glyphRows[i] = [
                new Text(new AnsiString(symStr, new NKStyle(ConsoleColor.Magenta, styles: NKTextStyles.BOLD))),
                new Text(new AnsiString(typeStr)),
                new Flex(
                    new IElement[] {
                        new Text(glyph.Width.ToAnsiString()),
                        new Text(
                            "x".ToAnsiString(),
                            sizing: new Sizing(Dimension.Chars(3), Dimension.Chars(1)),
                            textAlign: new NKAlign(CENTER, VerticalAlign.TOP)
                        ),
                        new Text(glyph.Height.ToAnsiString())
                    },
                    FlexDirection.ROW,
                    JustifyContent.SPACE_BETWEEN,
                    FlexAlign.STRETCH
                ),
                new Text(new AnsiString(baseStr)),
                new Text(new AnsiString(stylesStr, new NKStyle(symbol.Styles.Styles == NKTextStyles.NONE ? ConsoleColor.DarkGray : ConsoleColor.Cyan)))
            ];
        }

        var glyphsTable = new Table(
            glyphHeaders,
            glyphRows,
            NKTableStyle.GetAscii(features: NKTableStyle.Features.HEADER_SEPARATOR),
            columnAlignments: [RIGHT, LEFT, CENTER, RIGHT, RIGHT],
            cellPadding: new Spacing(0, 2)
        );

        NKConsole.WriteLine();
        NKWidgets.Render(glyphsTable);
        NKConsole.WriteLine();
    }

    private static void HandleInspectGlyph(string fontKey, string glyphInput, bool skipMeta = false, bool skipGlyph = false) {
        var font = LoadFont(fontKey);

        if (font == null) {
            PrintError($"Could not load font '{fontKey}'.");

            return;
        }

        if (font is not Tui.Fonts.NKFont nkFont) {
            PrintError($"Font '{fontKey}' of type '{font.GetType().Name}' does not support glyph inspection.");

            return;
        }

        NKConsole.WriteLine();

        // Search for the glyph in the font
        NKGlyphSymbol? matchedSymbol = null;
        NKGlyph?       matchedGlyph  = null;

        var searchChar      = '\0';
        var isSimpleSearch  = false;
        var normalizedInput = glyphInput.Trim();

        if (normalizedInput.Equals("[space]", StringComparison.OrdinalIgnoreCase) ||
            normalizedInput.Equals("space",   StringComparison.OrdinalIgnoreCase)
        ) {
            searchChar     = ' ';
            isSimpleSearch = true;
        }
        else if (
            normalizedInput.Equals("[tab]", StringComparison.OrdinalIgnoreCase) ||
            normalizedInput.Equals("tab",   StringComparison.OrdinalIgnoreCase)
        ) {
            searchChar     = '\t';
            isSimpleSearch = true;
        }
        else if (
            normalizedInput.Equals("[newline]", StringComparison.OrdinalIgnoreCase) ||
            normalizedInput.Equals("newline",   StringComparison.OrdinalIgnoreCase)
        ) {
            searchChar     = '\n';
            isSimpleSearch = true;
        }
        else if (
            normalizedInput.Equals("[return]", StringComparison.OrdinalIgnoreCase) ||
            normalizedInput.Equals("return",   StringComparison.OrdinalIgnoreCase) ||
            normalizedInput.Equals("cr",       StringComparison.OrdinalIgnoreCase)
        ) {
            searchChar     = '\r';
            isSimpleSearch = true;
        }
        else if (glyphInput.Length == 1) {
            searchChar     = glyphInput[0];
            isSimpleSearch = true;
        }

        foreach (var (sym, value) in nkFont.Glyphs) {
            if ((!isSimpleSearch || !sym.IsSimple || sym.SimpleSymbol != searchChar) &&
                (!sym.IsLigature || !sym.LigatureSymbol.Equals(glyphInput, StringComparison.Ordinal))
            )
                continue;

            matchedSymbol = sym;
            matchedGlyph  = value;

            break;
        }

        // If not found yet and not exactly matched, try case-insensitive ligature search
        if (matchedGlyph == null)
            foreach (var (sym, value) in nkFont.Glyphs) {
                if (!sym.IsLigature ||
                    !sym.LigatureSymbol.Equals(
                        glyphInput,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                    continue;

                matchedSymbol = sym;
                matchedGlyph  = value;

                break;
            }

        if (matchedSymbol == null || matchedGlyph == null) {
            PrintError($"Glyph '{glyphInput}' not found in font '{font.Name}'.");

            return;
        }

        if (skipMeta)
            goto Glyph;

        var symStr = matchedSymbol.Value.IsSimple
            ? FormatSymbol(matchedSymbol.Value.SimpleSymbol)
            : FormatLigature(matchedSymbol.Value.LigatureSymbol);

        var stylesStr = matchedSymbol.Value.Styles.Styles == NKTextStyles.NONE
            ? "None"
            : matchedSymbol.Value.Styles.Styles.ToString();

        var alignPointsStr = matchedGlyph.AlignPoints.Count != 0
            ? string.Join(", ", matchedGlyph.AlignPoints.Select(p => $"'{p.Character}' at {p.Position.X},{p.Position.Y}"))
            : "None";

        var metaHeaderStyle = new NKStyle(NKConsoleColor.WHITE, styles: NKTextStyles.BOLD);

        var metaRows = new List<IReadOnlyList<IElement>> {
            new Text[] {
                new AnsiString("Symbol:", metaHeaderStyle),
                symStr
            },
            new Text[] {
                new AnsiString("Type:", metaHeaderStyle),
                matchedSymbol.Value.IsSimple ? "Simple" : "Ligature"
            },
            new Text[] {
                new AnsiString("Dimensions:", metaHeaderStyle),
                $"{matchedGlyph.Width}x{matchedGlyph.Height}"
            },
            new Text[] {
                new AnsiString("Baseline Offset:", metaHeaderStyle),
                matchedGlyph.BaselineOffset.ToString()
            },
            new Text[] {
                new AnsiString("Styles:", metaHeaderStyle),
                stylesStr
            },
            new Text[] {
                new AnsiString("Align Points:", metaHeaderStyle),
                alignPointsStr
            }
        };

        // var metaTable = new Table(null, metaRows, NKTableStyle.GetNormal(features: NKTableStyle.Features.VERTICAL_ELEMENT_SEPARATOR));
        var metaTable = new Table(
            null,
            metaRows,
            NKTableStyle.GetBorderless(),
            columnAlignments: [RIGHT, LEFT]
        );

        NKWidgets.Render(metaTable);
        System.Console.WriteLine();

        Glyph:

        if (skipGlyph)
            return;

        // Visual Representation

        var baselineY   = matchedGlyph.Height + matchedGlyph.BaselineOffset - 1;
        var rowElements = new List<IElement>();

        for (var y = 0; y < matchedGlyph.Height; y++) {
            var cells = new List<AnsiChar>();

            for (var x = 0; x < matchedGlyph.Width; x++) {
                var cell = matchedGlyph.Glyph[x, y];

                switch (cell.Type) {
                    case GlyphCellType.BACKGROUND: {
                        cells.Add(new AnsiChar('·', new NKStyle(NKConsoleColor.DARK_GRAY)));

                        break;
                    }
                    case GlyphCellType.FOREGROUND: {
                        cells.Add(new AnsiChar('·', new NKStyle(NKConsoleColor.BLUE)));

                        break;
                    }
                    case GlyphCellType.CHARACTER: {
                        cells.Add(new AnsiChar(cell.Character, new NKStyle(NKConsoleColor.MAGENTA, styles: NKTextStyles.BOLD)));

                        break;
                    }
                }
            }

            if (y == baselineY) {
                cells.Add(new AnsiChar(' ', NKStyle.Default));
                cells.Add(new AnsiChar(' ', NKStyle.Default));

                foreach (var ch in "<-- Baseline")
                    cells.Add(new AnsiChar(ch, new NKStyle(styles: NKTextStyles.BOLD)));
            }

            rowElements.Add(new Text(new AnsiString(cells)));
        }

        // var visualBorder = new Border(
        //     element: new Flex(direction: FlexDirection.COLUMN, children: rowElements.ToArray()),
        //     style: NKBorderStyle.GetNormal(),
        //     padding: new Spacing(horizontal: Dimension.Chars(1), vertical: Dimension.Chars(0))
        // );

        NKWidgets.Render(new Flex(direction: FlexDirection.COLUMN, children: rowElements.ToArray()));

        // Baseline notes if outside grid
        if (baselineY >= matchedGlyph.Height) {
            var rowsBelow = baselineY - matchedGlyph.Height + 1;
            NKConsole.Write("  Note: ", ConsoleColor.Cyan);
            NKConsole.WriteLine($"Baseline is {rowsBelow} row(s) below the grid.", ConsoleColor.DarkGray);
        }
        else if (baselineY < 0) {
            var rowsAbove = -baselineY;
            NKConsole.Write("  Note: ", ConsoleColor.Cyan);
            NKConsole.WriteLine($"Baseline is {rowsAbove} row(s) above the grid.", ConsoleColor.DarkGray);
        }

        System.Console.WriteLine();
    }

    private static string FormatSymbol(char c) {
        return c switch {
            ' '  => "[Space]",
            '\t' => "[Tab]",
            '\n' => "[Newline]",
            '\r' => "[Carriage Return]",
            _    => $"'{c}'"
        };
    }

    private static string FormatLigature(string s) => $"\"{s}\"";

    private static IAsciiFont? LoadFont(string fontKey) {
        if (FontAtlas.TryGet(fontKey, out var asciiFont))
            return asciiFont;

        // 2. Try loading from internal storage
        var internalPath = Path.Combine(FONTS_STORAGE_DIR, fontKey);

        if (File.Exists(internalPath)) {
            var font = LoadFromFile(internalPath);

            if (font != null)
                return font;
        }
        else {
            string[] possibleExtensions = [".nkf", ".flf"];

            foreach (var ext in possibleExtensions) {
                var pathWithExt = Path.Combine(FONTS_STORAGE_DIR, fontKey + ext);

                if (!File.Exists(pathWithExt))
                    continue;

                var font = LoadFromFile(pathWithExt);

                if (font != null)
                    return font;
            }
        }

        // 3. Try loading from binary file path
        if (File.Exists(fontKey)) {
            var font = LoadFromFile(Path.GetFullPath(fontKey));

            if (font != null)
                return font;
        }

        // 4. Try loading as general XML path (directory or zip)
        if (!Directory.Exists(fontKey) && !File.Exists(fontKey))
            return null;

        var fullPath = Path.GetFullPath(fontKey);

        try {
            var font = NKFontSerializer.DeserializeXml(fullPath);

            if (font != null)
                return font;
        }
        catch {
            // Ignore and fall through
        }

        return null;
    }

    private static IAsciiFont? LoadFromFile(string fullPath) {
        try {
            using var fs = File.OpenRead(fullPath);

            if (fs.Length >= 5) {
                var buffer = new byte[5];
                var read   = fs.Read(buffer, 0, 5);

                if (read == 5) {
                    var magic = (uint)(buffer[0] | (buffer[1] << 8) | (buffer[2] << 16) | (buffer[3] << 24));

                    if (magic == 0x4E4B4642) {
                        // BINARY_MAGIC
                        fs.Position = 0;

                        return NKFontSerializer.DeserializeBinary(fs);
                    }

                    if (buffer[0] == 'f' && buffer[1] == 'l' && buffer[2] == 'f' && buffer[3] == '2' && buffer[4] == 'a') {
                        // FIGLET
                        fs.Position = 0;

                        return NKFontSerializer.DeserializeFiglet(fs, Path.GetFileNameWithoutExtension(fullPath));
                    }
                }
            }
        }
        catch {
            // Ignore
        }

        return null;
    }

    private static void HandleAdd(string fontPath) {
        var fullPath = Path.GetFullPath(fontPath);

        if (!File.Exists(fullPath)) {
            PrintError($"Font file '{fullPath}' does not exist.");

            return;
        }

        NKWidgets.Status(
            $"Validating font file '{Path.GetFileName(fullPath)}'...",
            ctx => {
                var font = LoadFromFile(fullPath);

                if (font == null) {
                    ctx.Fail("Failed to load font. The file is not a valid FIGlet (.flf) or NeoKolors binary (.nkf) font.");

                    return;
                }

                var destFileName = Path.GetFileName(fullPath);
                var destPath     = Path.Combine(FONTS_STORAGE_DIR, destFileName);

                ctx.Status = $"Importing font '{font.Name}' into internal storage...";

                try {
                    if (!Directory.Exists(FONTS_STORAGE_DIR))
                        Directory.CreateDirectory(FONTS_STORAGE_DIR);

                    File.Copy(fullPath, destPath, true);
                    ctx.Success($"Successfully added font '{font.Name}' to internal storage at '{destPath}'!");
                }
                catch (Exception ex) {
                    ctx.Fail($"Failed to save font to internal storage: {ex.Message}");
                }
            }
        );
    }

    private static void HandleRemove(string fontName) {
        if (string.IsNullOrWhiteSpace(fontName)) {
            PrintError("Font name cannot be empty.");

            return;
        }

        string[] candidates = [
            fontName,
            fontName + ".nkf",
            fontName + ".flf"
        ];

        var deleted = false;

        foreach (var c in candidates) {
            var path = Path.Combine(FONTS_STORAGE_DIR, c);

            if (!File.Exists(path))
                continue;

            try {
                File.Delete(path);
                PrintSuccess($"Successfully removed '{c}' from internal storage.");
                deleted = true;
            }
            catch (Exception ex) {
                PrintError($"Failed to delete '{c}': {ex.Message}");

                return;
            }
        }

        if (!deleted)
            PrintError($"Font '{fontName}' was not found in internal storage.");
    }

    private static void HandleCleanLogs() {
        var installDir = AppContext.BaseDirectory;
        var logsDir    = Path.Combine(installDir, "logs");

        if (!Directory.Exists(logsDir)) {
            PrintSuccess("No log directory found. Nothing to clean.");

            return;
        }

        NKWidgets.Status(
            "Cleaning application log files...",
            ctx => {
                try {
                    var files        = Directory.GetFiles(logsDir, "*.log");
                    var deletedCount = 0;
                    var failedCount  = 0;

                    foreach (var file in files)
                        try {
                            File.Delete(file);
                            deletedCount++;
                        }
                        catch (IOException) {
                            // Active log file might be locked by current process
                            failedCount++;
                        }
                        catch (Exception) {
                            failedCount++;
                        }

                    if (deletedCount > 0)
                        ctx.Success($"Successfully cleaned {deletedCount} log file(s)." + (failedCount > 0 ? $" ({failedCount} active files preserved)" : ""));
                    else if (failedCount > 0)
                        ctx.Success($"{failedCount} active log file(s) are currently in use by the running tool and were preserved.");
                    else
                        ctx.Success("No log files to clean.");
                }
                catch (Exception ex) {
                    ctx.Fail($"Failed to clean logs: {ex.Message}");
                }
            }
        );
    }

    private static void PrintError(string msg) {
        NKConsole.WriteLine(msg, NKConsoleColor.DARK_RED);
    }

    private static void PrintSuccess(string msg) {
        NKConsole.WriteLine(msg, NKConsoleColor.GREEN);
    }

    private static void PrintWarning(string msg) {
        NKConsole.WriteLine(msg, NKConsoleColor.YELLOW);
    }

    private static void PrintInfo(string msg) {
        NKConsole.WriteLine(msg);
    }
}