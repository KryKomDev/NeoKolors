// NeoKolors
// Copyright (c) 2026 KryKom

using System.Text;
using System.Xml.Linq;
using NeoKolors.Common;
using NeoKolors.Extensions;
using NeoKolors.Tui.Elements;
using NeoKolors.Tui.Fonts;
using NeoKolors.Tui.Fonts.Xml.V3;

namespace NeoKolors.Tools.NKFont;

/// <summary>
///     Encapsulates the loaded or newly created font project, its XML configuration,
///     glyph mapping, and associated ASCII glyph definitions.
/// </summary>
public sealed class FontProject {
    private const string XML_NAMESPACE = "https://krykomdev.github.io/NeoKolors/Schemas/Fonts/v3/";

    public string FontDirectory    { get; private set; } = string.Empty;
    public string ManifestFileName { get; set; }         = "manifest.nkfont";
    public string ConfigFileName   { get; set; }         = "Config.xml";
    public string MapFileName      { get; set; }         = "Map.xml";

    // Config metadata
    public string Name          { get; set; } = "NewFont";
    public string Author        { get; set; } = string.Empty;
    public string LicenseType   { get; set; } = "OFL-1.1";
    public string LicenseFile   { get; set; } = string.Empty;
    public bool   Ligatures     { get; set; } = true;
    public int    Leading       { get; set; } = 3;
    public int    LetterSpacing { get; set; } = 1;

    // Proportions
    public bool IsMonospace     { get; set; }
    public int  LetterWidth     { get; set; } = 5;
    public int  LetterHeight    { get; set; } = 7;
    public bool AlignToGrid     { get; set; }
    public int? MonoWordSpacing { get; set; }
    public bool Kerning         { get; set; } = true;
    public int  WordSpacing     { get; set; } = 3;

    // Defaults
    public string  AlignPointMarkers        { get; set; } = "+*";
    public string  Mask                     { get; set; } = string.Empty;
    public string? DefaultAlign             { get; set; }
    public string? DefaultAlignPointReplace { get; set; }

    // Glyphs & Files
    public List<GlyphItem>                    Glyphs { get; } = [];
    public Dictionary<string, GlyphFileEntry> Files  { get; } = new(StringComparer.OrdinalIgnoreCase);

    // Dirty tracking
    private bool _isConfigDirty;

    public bool IsDirty {
        get => _isConfigDirty || Glyphs.Any(g => g.IsModified) || Files.Values.Any(f => f.IsModified);
        set {
            _isConfigDirty = value;

            if (!value) {
                foreach (var g in Glyphs)
                    g.IsModified = false;

                foreach (var f in Files.Values)
                    f.IsModified = false;
            }
        }
    }

    public void MarkConfigDirty() => _isConfigDirty = true;

    public static string NormalizeRelativePath(string path) {
        if (string.IsNullOrWhiteSpace(path))
            return string.Empty;

        var norm = path.Trim().Replace('\\', '/');

        while (norm.StartsWith("./", StringComparison.Ordinal))
            norm = norm[2..];

        return norm.TrimStart('/');
    }

    public GlyphFileEntry GetOrCreateFile(string relativePath, List<string>? initialLines = null) {
        var norm = NormalizeRelativePath(relativePath);

        if (string.IsNullOrEmpty(norm))
            norm = "unnamed.nkg";

        if (Files.TryGetValue(norm, out var existing))
            return existing;

        var fullPath = string.IsNullOrEmpty(FontDirectory)
            ? norm
            : Path.IsPathRooted(relativePath)
                ? relativePath
                : Path.Combine(FontDirectory, norm);

        var existsOnDisk = !string.IsNullOrEmpty(FontDirectory) && File.Exists(fullPath);

        var lines = initialLines != null
            ? [.. initialLines]
            : existsOnDisk
                ? [.. File.ReadAllLines(fullPath, Encoding.UTF8)]
                : new List<string> { " " };

        if (lines.Count == 0)
            lines.Add(" ");

        var entry = new GlyphFileEntry {
            RelativePath = norm,
            Lines        = lines,
            ExistsOnDisk = existsOnDisk,
            IsModified   = initialLines != null && !existsOnDisk
        };

        Files[norm] = entry;

        return entry;
    }

    public void BindGlyphToFile(GlyphItem glyph) {
        if (!glyph.HasFile || string.IsNullOrWhiteSpace(glyph.FilePath))
            return;

        glyph.FilePath = NormalizeRelativePath(glyph.FilePath);
        var entry = GetOrCreateFile(glyph.FilePath, glyph.Lines.Count > 0 ? glyph.Lines : null);
        glyph.Lines = entry.Lines;
    }

    public List<GlyphItem> GetLinkedGlyphs(string? relativePath) {
        var norm = NormalizeRelativePath(relativePath ?? string.Empty);

        if (string.IsNullOrEmpty(norm))
            return [];

        return [
            .. Glyphs
                .Where(g => g.HasFile && NormalizeRelativePath(g.FilePath).Equals(norm, StringComparison.OrdinalIgnoreCase))
        ];
    }

    public void ScanProjectFiles() {
        var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            NormalizeRelativePath(ManifestFileName),
            NormalizeRelativePath(ConfigFileName),
            NormalizeRelativePath(MapFileName)
        };

        if (!string.IsNullOrEmpty(FontDirectory) && Directory.Exists(FontDirectory)) {
            foreach (var fullPath in Directory.EnumerateFiles(FontDirectory, "*", SearchOption.AllDirectories)) {
                var rel = NormalizeRelativePath(Path.GetRelativePath(FontDirectory, fullPath));

                if (excluded.Contains(rel))
                    continue;

                if (rel.StartsWith(".git/", StringComparison.OrdinalIgnoreCase) ||
                    rel.StartsWith("logs/", StringComparison.OrdinalIgnoreCase) ||
                    rel.EndsWith(".nkf", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!Files.TryGetValue(rel, out var file)) {
                    var lines = File.ReadAllLines(fullPath, Encoding.UTF8).ToList();

                    if (lines.Count == 0)
                        lines.Add(" ");

                    Files[rel] = new GlyphFileEntry {
                        RelativePath = rel,
                        Lines        = lines,
                        ExistsOnDisk = true,
                        IsModified   = false
                    };
                }
                else {
                    file.ExistsOnDisk = true;
                }
            }
        }

        // Ensure all file-backed glyphs share their GlyphFileEntry lines buffer
        foreach (var glyph in Glyphs) {
            if (!glyph.HasFile || string.IsNullOrWhiteSpace(glyph.FilePath))
                continue;

            BindGlyphToFile(glyph);
        }
    }

    public bool DeleteFile(string relativePath) {
        var norm = NormalizeRelativePath(relativePath);

        if (string.IsNullOrEmpty(norm))
            return false;

        var removed = Files.Remove(norm);

        if (!string.IsNullOrEmpty(FontDirectory)) {
            var fullPath = Path.Combine(FontDirectory, norm);

            if (File.Exists(fullPath)) {
                File.Delete(fullPath);
                removed = true;
            }
        }

        return removed;
    }

    public List<TreeViewItem<string>> BuildFileTreeNodes() {
        var rootBuilder = new DirNodeBuilder(string.Empty, string.Empty);

        foreach (var entry in Files.Values.OrderBy(f => f.RelativePath, StringComparer.OrdinalIgnoreCase)) {
            var parts = entry.RelativePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0)
                continue;

            var current = rootBuilder;
            var accPath = string.Empty;

            for (var i = 0; i < parts.Length - 1; i++) {
                var dirName = parts[i];
                accPath = string.IsNullOrEmpty(accPath) ? dirName : $"{accPath}/{dirName}";

                if (!current.SubDirs.TryGetValue(dirName, out var sub)) {
                    sub                      = new DirNodeBuilder(dirName, accPath);
                    current.SubDirs[dirName] = sub;
                }

                current = sub;
            }

            current.Files.Add((parts[^1], entry));
        }

        return rootBuilder.ToTreeItems(this);
    }

    private sealed class DirNodeBuilder(string name, string relativePath) {
        public string                                    Name         { get; } = name;
        public string                                    RelativePath { get; } = relativePath;
        public Dictionary<string, DirNodeBuilder>        SubDirs      { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<(string Name, GlyphFileEntry Entry)> Files        { get; } = [];

        public List<TreeViewItem<string>> ToTreeItems(FontProject project) {
            var result = new List<TreeViewItem<string>>();

            foreach (var dir in SubDirs.Values.OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)) {
                var children = dir.ToTreeItems(project);

                result.Add(
                    new TreeViewItem<string>(
                        dir.RelativePath,
                        new AnsiString(dir.Name + "/", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)),
                        children,
                        true
                    )
                );
            }

            foreach (var (fileName, entry) in Files.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)) {
                var linked = project.GetLinkedGlyphs(entry.RelativePath);

                var labelStyle = entry.IsModified
                    ? new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)
                    : linked.Count > 0
                        ? new NKStyle(NKColor.Gray)
                        : new NKStyle(NKColor.DarkGray);

                var labelText = entry.IsModified ? $"{fileName}*" : fileName;

                var badge = linked.Count > 0
                    ? new AnsiString($"[{linked.Count}]", new NKStyle(NKColor.DarkGray))
                    : new AnsiString("(unlinked)",        new NKStyle(NKColor.DarkGray));

                result.Add(
                    new TreeViewItem<string>(
                        entry.RelativePath,
                        new AnsiString(labelText, labelStyle),
                        isBranch: false,
                        badge: badge
                    )
                );
            }

            return result;
        }
    }

    /// <summary>
    ///     Loads an existing font project from the specified directory or scaffolds a new one if
    ///     not found.
    /// </summary>
    public static FontProject Load(string path) {
        var fullPath = Path.GetFullPath(path);
        var project  = new FontProject { FontDirectory = fullPath };

        if (!Directory.Exists(fullPath)) {
            Directory.CreateDirectory(fullPath);
            project.InitializeBlank();
            project.Save();

            return project;
        }

        var manifestPath = Path.Combine(fullPath, "manifest.nkfont");
        var configPath   = Path.Combine(fullPath, "Config.xml");
        var mapPath      = Path.Combine(fullPath, "Map.xml");

        if (File.Exists(manifestPath)) {
            try {
                var doc  = XDocument.Load(manifestPath);
                var root = doc.Root;

                if (root != null) {
                    var cfgElem = root.Element("Config");

                    if (cfgElem != null && !string.IsNullOrWhiteSpace(cfgElem.Value)) {
                        project.ConfigFileName = cfgElem.Value.Trim();
                        configPath             = Path.Combine(fullPath, project.ConfigFileName);
                    }

                    var mapElem = root.Element("Map");

                    if (mapElem != null && !string.IsNullOrWhiteSpace(mapElem.Value)) {
                        project.MapFileName = mapElem.Value.Trim();
                        mapPath             = Path.Combine(fullPath, project.MapFileName);
                    }
                }
            }
            catch {
                // Fall back to default names
            }
        }

        if (!File.Exists(configPath) && !File.Exists(mapPath)) {
            // Folder is empty or has no font definition -> initialize template
            var folderName = Path.GetFileName(fullPath.TrimEnd('/', '\\'));

            if (!string.IsNullOrWhiteSpace(folderName))
                project.Name = folderName;

            project.InitializeBlank();
            project.Save();

            return project;
        }

        // Parse Config.xml
        if (File.Exists(configPath)) {
            try {
                project.LoadConfig(configPath);
            }
            catch {
                // Keep defaults if parsing failed partially
            }
        }

        // Parse Map.xml
        if (File.Exists(mapPath)) {
            try {
                project.LoadMap(mapPath);
            }
            catch {
                // Keep loaded glyphs
            }
        }

        project.ScanProjectFiles();
        project.IsDirty = false;

        return project;
    }

    /// <summary>
    ///     Returns <see langword="true" /> when the specified directory exists and contains a
    ///     valid XML font project file.
    /// </summary>
    public static bool LooksLikeProjectDirectory(string path) {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        var fullPath = Path.GetFullPath(path.Trim());

        if (!Directory.Exists(fullPath))
            return false;

        return File.Exists(Path.Combine(fullPath, "manifest.nkfont")) ||
            File.Exists(Path.Combine(fullPath,    "Config.xml"))      ||
            File.Exists(Path.Combine(fullPath,    "Map.xml"));
    }

    /// <summary>
    ///     Creates and saves a brand new blank font project in the target directory.
    /// </summary>
    public static FontProject CreateNew(string directory, string? fontName = null) {
        var fullPath = Path.GetFullPath(directory.Trim());
        Directory.CreateDirectory(fullPath);

        var resolvedName = string.IsNullOrWhiteSpace(fontName)
            ? Path.GetFileName(fullPath.TrimEnd('/', '\\'))
            : fontName.Trim();

        if (string.IsNullOrWhiteSpace(resolvedName))
            resolvedName = "NewFont";

        var project = new FontProject {
            FontDirectory = fullPath,
            Name          = resolvedName
        };

        project.InitializeBlank();
        project.Save();

        return project;
    }

    /// <summary>
    ///     Retargets this project to a different directory and writes all configuration, map, and
    ///     glyph files there.
    /// </summary>
    public void SaveAs(string targetDirectory) {
        FontDirectory = Path.GetFullPath(targetDirectory.Trim());

        foreach (var entry in Files.Values)
            entry.ExistsOnDisk = false;

        Save();
    }

    private void LoadConfig(string path) {
        var doc  = XDocument.Load(path);
        var root = doc.Root;

        if (root == null)
            return;

        var ns = root.Name.Namespace;

        var nameElem = root.Element(ns + "Name");

        if (nameElem != null)
            Name = nameElem.Value.Trim();

        var authorElem = root.Element(ns + "Author");

        if (authorElem != null)
            Author = authorElem.Value.Trim();

        var licenseElem = root.Element(ns + "LicenseType");

        if (licenseElem != null)
            LicenseType = licenseElem.Value.Trim();

        var licenseFileElem = root.Element(ns + "LicenseFile");

        if (licenseFileElem != null)
            LicenseFile = licenseFileElem.Value.Trim();

        var ligaturesElem = root.Element(ns + "Ligatures");

        if (ligaturesElem != null && bool.TryParse(ligaturesElem.Value.Trim(), out var lig))
            Ligatures = lig;

        var leadingElem = root.Element(ns + "Leading");

        if (leadingElem != null && int.TryParse(leadingElem.Value.Trim(), out var l))
            Leading = l;

        var letterSpacingElem = root.Element(ns + "LetterSpacing");

        if (letterSpacingElem != null && int.TryParse(letterSpacingElem.Value.Trim(), out var ls))
            LetterSpacing = ls;

        var monospaceElem = root.Element(ns + "Monospace");
        var variableElem  = root.Element(ns + "Variable");

        if (monospaceElem != null) {
            IsMonospace = true;
            var wElem = monospaceElem.Element(ns + "LetterWidth");

            if (wElem != null && int.TryParse(wElem.Value.Trim(), out var w))
                LetterWidth = w;

            var hElem = monospaceElem.Element(ns + "LetterHeight");

            if (hElem != null && int.TryParse(hElem.Value.Trim(), out var h))
                LetterHeight = h;

            var alignGridElem = monospaceElem.Element(ns + "AlignToGrid");

            if (alignGridElem != null && bool.TryParse(alignGridElem.Value.Trim(), out var atg))
                AlignToGrid = atg;

            var monoWsElem = monospaceElem.Element(ns + "WordSpacing");

            if (monoWsElem != null && int.TryParse(monoWsElem.Value.Trim(), out var mws))
                MonoWordSpacing = mws;
        }
        else if (variableElem != null) {
            IsMonospace = false;
            var kernElem = variableElem.Element(ns + "Kerning");

            if (kernElem != null && bool.TryParse(kernElem.Value.Trim(), out var k))
                Kerning = k;

            var wsElem = variableElem.Element(ns + "WordSpacing");

            if (wsElem != null && int.TryParse(wsElem.Value.Trim(), out var ws))
                WordSpacing = ws;
        }

        var defaultsElem = root.Element(ns + "Defaults");

        if (defaultsElem != null) {
            var markersElem = defaultsElem.Element(ns + "AlignPointMarkers");

            if (markersElem != null)
                AlignPointMarkers = markersElem.Value;

            var maskElem = defaultsElem.Element(ns + "Mask");

            if (maskElem != null)
                Mask = maskElem.Value;

            var alignElem = defaultsElem.Element(ns + "Align");

            if (alignElem != null)
                DefaultAlign = alignElem.Value.Trim();

            var replaceElem = defaultsElem.Element(ns + "AlignPointReplace");

            if (replaceElem != null)
                DefaultAlignPointReplace = replaceElem.Value.Trim();
        }
    }

    private void LoadMap(string path) {
        Glyphs.Clear();
        Files.Clear();
        var doc  = XDocument.Load(path);
        var root = doc.Root;

        if (root == null)
            return;

        foreach (var elem in root.Elements()) {
            var localName = elem.Name.LocalName;

            GlyphDefinitionType? type = localName.ToLowerInvariant() switch {
                "component"     => GlyphDefinitionType.COMPONENT,
                "ligature"      => GlyphDefinitionType.LIGATURE,
                "compound"      => GlyphDefinitionType.COMPOUND,
                "autocompound"  => GlyphDefinitionType.AUTO_COMPOUND,
                "underline"     => GlyphDefinitionType.UNDERLINE,
                "strikethrough" => GlyphDefinitionType.STRIKETHROUGH,
                _               => null
            };

            if (!type.HasValue)
                continue;

            var symAttr         = elem.Attribute("Symbol")?.Value ?? string.Empty;
            var idAttr          = elem.Attribute("Id")?.Value;
            var fileAttr        = NormalizeRelativePath(elem.Attribute("File")?.Value ?? string.Empty);
            var baselineStr     = elem.Attribute("Baseline")?.Value;
            var stylesStr       = elem.Attribute("Styles")?.Value;
            var alignPtsStr     = elem.Attribute("AlignPoints")?.Value;
            var alignMarkersStr = elem.Attribute("AlignPointMarkers")?.Value;
            var alignReplaceStr = elem.Attribute("AlignPointReplace")?.Value;
            var maskStr         = elem.Attribute("Mask")?.Value;
            var mainAttr        = elem.Attribute("Main")?.Value      ?? string.Empty;
            var secondaryAttr   = elem.Attribute("Secondary")?.Value ?? string.Empty;
            var alignAttr       = elem.Attribute("Align")?.Value;
            var baseAttr        = elem.Attribute("Base")?.Value ?? string.Empty;
            var isBaseMainStr   = elem.Attribute("IsBaseMain")?.Value;
            var secAfterBaseStr = elem.Attribute("SecondaryAfterBase")?.Value;
            var aboveLettersStr = elem.Attribute("AboveLetters")?.Value;

            var baseline = 0;

            if (!string.IsNullOrEmpty(baselineStr) && int.TryParse(baselineStr, out var b))
                baseline = b;

            var styles = NKTextStyles.NONE;

            if (!string.IsNullOrEmpty(stylesStr) && Enum.TryParse<NKTextStyles>(stylesStr.Replace('-', '_'), true, out var st))
                styles = st;

            _ = bool.TryParse(isBaseMainStr,   out var isBaseMain);
            _ = bool.TryParse(secAfterBaseStr, out var secAfterBase);
            _ = bool.TryParse(aboveLettersStr, out var aboveLetters);

            var appGroups = elem.Elements()
                .Where(e => e.Name.LocalName.Equals("ApplicableGroup", StringComparison.OrdinalIgnoreCase))
                .Select(e => e.Value.Trim())
                .Where(v => !string.IsNullOrEmpty(v))
                .ToList();

            var appChars = elem.Elements()
                .Where(e => e.Name.LocalName.Equals("ApplicableChars", StringComparison.OrdinalIgnoreCase))
                .Select(e => e.Value)
                .Where(v => !string.IsNullOrEmpty(v))
                .ToList();

            var unescapedSymbol = type.Value is GlyphDefinitionType.LIGATURE or GlyphDefinitionType.AUTO_COMPOUND
                ? symAttr
                : UnescapeSymbol(symAttr);

            var item = new GlyphItem {
                Type               = type.Value,
                Symbol             = unescapedSymbol,
                Id                 = idAttr,
                FilePath           = fileAttr,
                Baseline           = baseline,
                Styles             = styles,
                AlignPoints        = alignPtsStr,
                AlignPointMarkers  = alignMarkersStr,
                AlignPointReplace  = alignReplaceStr,
                Mask               = maskStr,
                Main               = mainAttr,
                Secondary          = secondaryAttr,
                Align              = alignAttr,
                Base               = baseAttr,
                IsBaseMain         = isBaseMain,
                SecondaryAfterBase = secAfterBase,
                ApplicableGroups   = appGroups.Count > 0 ? string.Join(", ", appGroups) : null,
                ApplicableChars    = appChars.Count  > 0 ? string.Concat(appChars) : null,
                AboveLetters       = aboveLetters
            };

            if (item.HasFile && !string.IsNullOrEmpty(fileAttr))
                BindGlyphToFile(item);

            Glyphs.Add(item);
        }
    }

    /// <summary>
    ///     Initializes standard template structure for a new font.
    /// </summary>
    public void InitializeBlank() {
        Glyphs.Clear();
        Files.Clear();

        var sampleA = new GlyphItem {
            Type     = GlyphDefinitionType.COMPONENT,
            Symbol   = "a",
            FilePath = "lowercase/a.nkg",
            Baseline = 0,
            Lines = [
                "+__ _ ",
                "/ _` |",
                "\\__,_|"
            ]
        };

        var sampleB = new GlyphItem {
            Type     = GlyphDefinitionType.COMPONENT,
            Symbol   = "b",
            FilePath = "lowercase/b.nkg",
            Baseline = 0,
            Lines = [
                "+_    ",
                "| |__ ",
                "|_.__/"
            ]
        };

        var sampleCapA = new GlyphItem {
            Type     = GlyphDefinitionType.COMPONENT,
            Symbol   = "A",
            FilePath = "uppercase/A.nkg",
            Baseline = 0,
            Lines = [
                "+  _   ",
                "  / \\  ",
                " / _ \\ ",
                "/_/ \\_\\"
            ]
        };

        Glyphs.Add(sampleA);
        Glyphs.Add(sampleB);
        Glyphs.Add(sampleCapA);

        BindGlyphToFile(sampleA);
        BindGlyphToFile(sampleB);
        BindGlyphToFile(sampleCapA);

        IsDirty = true;
    }

    /// <summary>
    ///     Saves all configuration, map entries, and glyph files to disk.
    /// </summary>
    public void Save() {
        if (!Directory.Exists(FontDirectory))
            Directory.CreateDirectory(FontDirectory);

        // 1. Save manifest.nkfont
        var manifestPath    = Path.Combine(FontDirectory, ManifestFileName);
        var manifestContent = $"<FontManifest>{Environment.NewLine}    <Config>{ConfigFileName}</Config>{Environment.NewLine}    <Map>{MapFileName}</Map>{Environment.NewLine}</FontManifest>";
        File.WriteAllText(manifestPath, manifestContent, Encoding.UTF8);

        // 2. Save Config.xml
        var configSb = new StringBuilder();
        configSb.AppendLine($"<FontConfig xmlns=\"{XML_NAMESPACE}\">");
        configSb.AppendLine($"    <Name>{SecurityElementEscape(Name)}</Name>");

        if (!string.IsNullOrWhiteSpace(Author))
            configSb.AppendLine($"    <Author>{SecurityElementEscape(Author)}</Author>");

        if (!string.IsNullOrWhiteSpace(LicenseType))
            configSb.AppendLine($"    <LicenseType>{SecurityElementEscape(LicenseType)}</LicenseType>");

        if (!string.IsNullOrWhiteSpace(LicenseFile))
            configSb.AppendLine($"    <LicenseFile>{SecurityElementEscape(LicenseFile)}</LicenseFile>");

        configSb.AppendLine($"    <Ligatures>{(Ligatures ? "true" : "false")}</Ligatures>");
        configSb.AppendLine($"    <LetterSpacing>{LetterSpacing}</LetterSpacing>");
        configSb.AppendLine($"    <Leading>{Leading}</Leading>");

        if (IsMonospace) {
            configSb.AppendLine("    <Monospace>");
            configSb.AppendLine($"        <LetterWidth>{LetterWidth}</LetterWidth>");
            configSb.AppendLine($"        <LetterHeight>{LetterHeight}</LetterHeight>");

            if (AlignToGrid)
                configSb.AppendLine("        <AlignToGrid>true</AlignToGrid>");

            if (MonoWordSpacing.HasValue)
                configSb.AppendLine($"        <WordSpacing>{MonoWordSpacing.Value}</WordSpacing>");

            configSb.AppendLine("    </Monospace>");
        }
        else {
            configSb.AppendLine("    <Variable>");
            configSb.AppendLine($"        <Kerning>{(Kerning ? "true" : "false")}</Kerning>");
            configSb.AppendLine($"        <WordSpacing>{WordSpacing}</WordSpacing>");
            configSb.AppendLine("    </Variable>");
        }

        if (!string.IsNullOrWhiteSpace(AlignPointMarkers) || !string.IsNullOrWhiteSpace(Mask) ||
            !string.IsNullOrWhiteSpace(DefaultAlign)      || !string.IsNullOrWhiteSpace(DefaultAlignPointReplace)) {
            configSb.AppendLine("    <Defaults>");

            if (!string.IsNullOrWhiteSpace(Mask))
                configSb.AppendLine($"        <Mask>{SecurityElementEscape(Mask)}</Mask>");

            if (!string.IsNullOrWhiteSpace(AlignPointMarkers))
                configSb.AppendLine($"        <AlignPointMarkers>{SecurityElementEscape(AlignPointMarkers)}</AlignPointMarkers>");

            if (!string.IsNullOrWhiteSpace(DefaultAlign))
                configSb.AppendLine($"        <Align>{SecurityElementEscape(DefaultAlign)}</Align>");

            if (!string.IsNullOrWhiteSpace(DefaultAlignPointReplace))
                configSb.AppendLine($"        <AlignPointReplace>{SecurityElementEscape(DefaultAlignPointReplace)}</AlignPointReplace>");

            configSb.AppendLine("    </Defaults>");
        }

        configSb.AppendLine("</FontConfig>");

        var configPath = Path.Combine(FontDirectory, ConfigFileName);
        File.WriteAllText(configPath, configSb.ToString(), Encoding.UTF8);

        // 3. Save Map.xml
        var mapSb = new StringBuilder();
        mapSb.AppendLine($"<FontMap xmlns=\"{XML_NAMESPACE}\">");

        foreach (var g in Glyphs) {
            var tag = g.Type switch {
                GlyphDefinitionType.COMPONENT     => "Component",
                GlyphDefinitionType.LIGATURE      => "Ligature",
                GlyphDefinitionType.COMPOUND      => "Compound",
                GlyphDefinitionType.AUTO_COMPOUND => "AutoCompound",
                GlyphDefinitionType.UNDERLINE     => "Underline",
                GlyphDefinitionType.STRIKETHROUGH => "Strikethrough",
                _                                 => "Component"
            };

            mapSb.Append($"    <{tag}");

            switch (g.Type) {
                case GlyphDefinitionType.COMPONENT:
                case GlyphDefinitionType.LIGATURE: {
                    var symEscaped = g.Type == GlyphDefinitionType.LIGATURE
                        ? SecurityElementEscape(g.Symbol)
                        : SecurityElementEscape(EscapeSymbol(g.Symbol));

                    mapSb.Append($" Symbol=\"{symEscaped}\" File=\"{SecurityElementEscape(NormalizeRelativePath(g.FilePath))}\"");

                    if (!string.IsNullOrWhiteSpace(g.Id))
                        mapSb.Append($" Id=\"{SecurityElementEscape(g.Id)}\"");

                    if (g.Baseline != 0)
                        mapSb.Append($" Baseline=\"{g.Baseline}\"");

                    if (g.Styles != NKTextStyles.NONE)
                        mapSb.Append($" Styles=\"{g.Styles.ToString().ToLowerInvariant()}\"");

                    if (!string.IsNullOrWhiteSpace(g.AlignPoints))
                        mapSb.Append($" AlignPoints=\"{SecurityElementEscape(g.AlignPoints)}\"");

                    if (!string.IsNullOrWhiteSpace(g.AlignPointMarkers))
                        mapSb.Append($" AlignPointMarkers=\"{SecurityElementEscape(g.AlignPointMarkers)}\"");

                    if (!string.IsNullOrWhiteSpace(g.AlignPointReplace))
                        mapSb.Append($" AlignPointReplace=\"{SecurityElementEscape(g.AlignPointReplace)}\"");

                    if (!string.IsNullOrWhiteSpace(g.Mask))
                        mapSb.Append($" Mask=\"{SecurityElementEscape(g.Mask)}\"");

                    mapSb.AppendLine("/>");

                    break;
                }

                case GlyphDefinitionType.COMPOUND: {
                    var symEscaped = SecurityElementEscape(EscapeSymbol(g.Symbol));
                    mapSb.Append($" Symbol=\"{symEscaped}\" Main=\"{SecurityElementEscape(g.Main)}\" Secondary=\"{SecurityElementEscape(g.Secondary)}\"");

                    if (!string.IsNullOrWhiteSpace(g.Id))
                        mapSb.Append($" Id=\"{SecurityElementEscape(g.Id)}\"");

                    if (!string.IsNullOrWhiteSpace(g.Align))
                        mapSb.Append($" Align=\"{SecurityElementEscape(g.Align)}\"");

                    if (!string.IsNullOrWhiteSpace(g.AlignPoints))
                        mapSb.Append($" AlignPoints=\"{SecurityElementEscape(g.AlignPoints)}\"");

                    if (g.Styles != NKTextStyles.NONE)
                        mapSb.Append($" Styles=\"{g.Styles.ToString().ToLowerInvariant()}\"");

                    mapSb.AppendLine("/>");

                    break;
                }

                case GlyphDefinitionType.AUTO_COMPOUND: {
                    mapSb.Append($" Symbol=\"{SecurityElementEscape(g.Symbol)}\" Base=\"{SecurityElementEscape(g.Base)}\"");
                    mapSb.Append($" IsBaseMain=\"{(g.IsBaseMain ? "true" : "false")}\"");

                    if (g.SecondaryAfterBase)
                        mapSb.Append(" SecondaryAfterBase=\"true\"");

                    if (!string.IsNullOrWhiteSpace(g.Align))
                        mapSb.Append($" Align=\"{SecurityElementEscape(g.Align)}\"");

                    if (!string.IsNullOrWhiteSpace(g.AlignPoints))
                        mapSb.Append($" AlignPoints=\"{SecurityElementEscape(g.AlignPoints)}\"");

                    if (g.Styles != NKTextStyles.NONE)
                        mapSb.Append($" Styles=\"{g.Styles.ToString().ToLowerInvariant()}\"");

                    var hasChildren = !string.IsNullOrWhiteSpace(g.ApplicableGroups) || !string.IsNullOrEmpty(g.ApplicableChars);

                    if (!hasChildren) {
                        mapSb.AppendLine("/>");
                    }
                    else {
                        mapSb.AppendLine(">");

                        if (!string.IsNullOrWhiteSpace(g.ApplicableGroups))
                            mapSb.AppendLine($"        <ApplicableGroup>{SecurityElementEscape(g.ApplicableGroups.Trim())}</ApplicableGroup>");

                        if (!string.IsNullOrEmpty(g.ApplicableChars))
                            mapSb.AppendLine($"        <ApplicableChars>{SecurityElementEscape(g.ApplicableChars)}</ApplicableChars>");

                        mapSb.AppendLine("    </AutoCompound>");
                    }

                    break;
                }

                case GlyphDefinitionType.UNDERLINE:
                case GlyphDefinitionType.STRIKETHROUGH: {
                    mapSb.Append($" File=\"{SecurityElementEscape(NormalizeRelativePath(g.FilePath))}\" Baseline=\"{g.Baseline}\" AboveLetters=\"{(g.AboveLetters ? "true" : "false")}\"");

                    if (!string.IsNullOrWhiteSpace(g.Mask))
                        mapSb.Append($" Mask=\"{SecurityElementEscape(g.Mask)}\"");

                    mapSb.AppendLine("/>");

                    break;
                }
            }
        }

        mapSb.AppendLine("</FontMap>");

        var mapPath = Path.Combine(FontDirectory, MapFileName);
        File.WriteAllText(mapPath, mapSb.ToString(), Encoding.UTF8);

        // 4. Save all glyph files (both mapped and unlinked edited files)
        foreach (var g in Glyphs) {
            if (g.HasFile && !string.IsNullOrWhiteSpace(g.FilePath))
                BindGlyphToFile(g);
        }

        foreach (var entry in Files.Values) {
            var fullGlyphPath = Path.IsPathRooted(entry.RelativePath)
                ? entry.RelativePath
                : Path.Combine(FontDirectory, entry.RelativePath);

            var parentDir = Path.GetDirectoryName(fullGlyphPath);

            if (!string.IsNullOrEmpty(parentDir) && !Directory.Exists(parentDir))
                Directory.CreateDirectory(parentDir);

            File.WriteAllLines(fullGlyphPath, entry.Lines, Encoding.UTF8);
            entry.ExistsOnDisk = true;
            entry.IsModified   = false;
        }

        IsDirty = false;
    }

    /// <summary>
    ///     Compiles this project to a binary .nkf font file, returning both the output file path
    ///     and any compiler warnings.
    /// </summary>
    public (string OutputPath, int GlyphCount, IReadOnlyList<string> Warnings) CompileDetailed(string? outputPath = null) {
        Save();

        var result = NKFontSerializer.TryDeserializeXml(FontDirectory);

        if (!result.Success || result.Font == null)
            throw new InvalidOperationException(result.FormatErrorSummary(maxErrors: 8));

        var font = result.Font;

        string targetFile;

        if (!string.IsNullOrWhiteSpace(outputPath)) {
            targetFile = Path.GetFullPath(outputPath);
        }
        else {
            var safeName = string.Join("_", font.Name.Split(Path.GetInvalidFileNameChars()));
            targetFile = Path.Combine(FontDirectory, $"{safeName}.nkf");
        }

        NKFontSerializer.SerializeBinary(font, targetFile);

        return (targetFile, font.Glyphs.Count, result.Warnings);
    }

    /// <summary>
    ///     Compiles this project to a binary .nkf font file.
    /// </summary>
    public string Compile(string? outputPath = null) => CompileDetailed(outputPath).OutputPath;

    /// <summary>
    ///     Constructs an in-memory NKFont instance reflecting current project state for immediate
    ///     live rendering.
    /// </summary>
    public Tui.Fonts.NKFont? BuildRuntimeFont() {
        try {
            var defaults = new XmlDefaultFontConfig();

            if (!string.IsNullOrEmpty(AlignPointMarkers))
                defaults.AlignPointMarkers = AlignPointMarkers.ToCharArray();

            if (!string.IsNullOrWhiteSpace(Mask) && XmlGlyphMask.TryParse(Mask, out var parsedDefaultMask))
                defaults.Mask = parsedDefaultMask.Value;

            if (!string.IsNullOrWhiteSpace(DefaultAlign) && XmlGlyphAlign.TryParse(DefaultAlign, out var parsedDefaultAlign))
                defaults.Align = parsedDefaultAlign.Value;

            if (!string.IsNullOrWhiteSpace(DefaultAlignPointReplace) &&
                XmlGlyphAlignPointReplace.TryParse(DefaultAlignPointReplace, out var parsedDefaultApr))
                defaults.AlignPointReplace = parsedDefaultApr.Value;

            var xmlConfig = new XmlFontConfig {
                Name          = string.IsNullOrWhiteSpace(Name) ? "Font" : Name,
                Author        = Author,
                LicenseType   = LicenseType,
                LicenseFile   = LicenseFile,
                Ligatures     = Ligatures,
                Leading       = Math.Max(1, Leading),
                LetterSpacing = LetterSpacing,
                Defaults      = defaults,
                FontSpacing = IsMonospace
                    ? new XmlMonospacedFontConfig {
                        LetterWidth  = Math.Max(1, LetterWidth),
                        LetterHeight = Math.Max(1, LetterHeight),
                        AlignToGrid  = AlignToGrid,
                        WordSpacing  = MonoWordSpacing
                    }
                    : new XmlVariableFontConfig {
                        Kerning     = Kerning,
                        WordSpacing = WordSpacing
                    }
            };

            var defs = new List<(XmlGlyphDef Definition, string[]? Lines)>(Glyphs.Count);

            foreach (var item in Glyphs) {
                switch (item.Type) {
                    case GlyphDefinitionType.COMPONENT: {
                        if ((string.IsNullOrEmpty(item.Symbol) && string.IsNullOrWhiteSpace(item.Id)) || item.Lines.Count == 0)
                            continue;

                        var comp = new XmlComponentGlyphDef {
                            Symbol   = !string.IsNullOrEmpty(item.Symbol) ? item.Symbol[0] : '\0',
                            File     = item.FilePath ?? string.Empty,
                            Baseline = item.Baseline,
                            Styles   = item.Styles
                        };

                        if (!string.IsNullOrWhiteSpace(item.Id))
                            comp.Id = item.Id.Trim();

                        if (!string.IsNullOrWhiteSpace(item.AlignPoints))
                            comp.AlignPoints = XmlGlyphAlignPoint.ParseArray(item.AlignPoints);

                        if (item.AlignPointMarkers != null)
                            comp.AlignPointMarkers = item.AlignPointMarkers.ToCharArray();

                        if (!string.IsNullOrWhiteSpace(item.AlignPointReplace) &&
                            XmlGlyphAlignPointReplace.TryParse(item.AlignPointReplace, out var compApr))
                            comp.AlignPointReplace = compApr.Value;

                        if (!string.IsNullOrWhiteSpace(item.Mask) && XmlGlyphMask.TryParse(item.Mask, out var compMask))
                            comp.Mask = compMask.Value;

                        defs.Add((comp, [.. item.Lines]));

                        break;
                    }

                    case GlyphDefinitionType.LIGATURE: {
                        if (string.IsNullOrEmpty(item.Symbol) || item.Lines.Count == 0)
                            continue;

                        var lig = new XmlLigatureGlyphDef {
                            Symbol   = item.Symbol,
                            File     = item.FilePath ?? string.Empty,
                            Baseline = item.Baseline,
                            Styles   = item.Styles
                        };

                        if (!string.IsNullOrWhiteSpace(item.Id))
                            lig.Id = item.Id.Trim();

                        if (!string.IsNullOrWhiteSpace(item.AlignPoints))
                            lig.AlignPoints = XmlGlyphAlignPoint.ParseArray(item.AlignPoints);

                        if (item.AlignPointMarkers != null)
                            lig.AlignPointMarkers = item.AlignPointMarkers.ToCharArray();

                        if (!string.IsNullOrWhiteSpace(item.AlignPointReplace) &&
                            XmlGlyphAlignPointReplace.TryParse(item.AlignPointReplace, out var ligApr))
                            lig.AlignPointReplace = ligApr.Value;

                        if (!string.IsNullOrWhiteSpace(item.Mask) && XmlGlyphMask.TryParse(item.Mask, out var ligMask))
                            lig.Mask = ligMask.Value;

                        defs.Add((lig, [.. item.Lines]));

                        break;
                    }

                    case GlyphDefinitionType.COMPOUND: {
                        if (string.IsNullOrEmpty(item.Symbol) || string.IsNullOrWhiteSpace(item.Main) || string.IsNullOrWhiteSpace(item.Secondary))
                            continue;

                        var cpd = new XmlCompoundGlyphDef {
                            Symbol    = item.Symbol[0],
                            Main      = item.Main,
                            Secondary = item.Secondary,
                            Styles    = item.Styles
                        };

                        if (!string.IsNullOrWhiteSpace(item.Id))
                            cpd.Id = item.Id.Trim();

                        if (!string.IsNullOrWhiteSpace(item.Align) && XmlGlyphAlign.TryParse(item.Align, out var cpdAlign))
                            cpd.Align = cpdAlign.Value;

                        if (!string.IsNullOrWhiteSpace(item.AlignPoints))
                            cpd.AlignPoints = XmlGlyphAlignPoint.ParseArray(item.AlignPoints);

                        defs.Add((cpd, null));

                        break;
                    }

                    case GlyphDefinitionType.AUTO_COMPOUND: {
                        if (string.IsNullOrEmpty(item.Symbol) || string.IsNullOrWhiteSpace(item.Base))
                            continue;

                        if (!char.TryParseEsc(item.Symbol, out var autoSym))
                            autoSym = item.Symbol[0];

                        var autoDef = new XmlAutoCompoundGlyphDef {
                            Symbol             = autoSym,
                            Base               = item.Base,
                            IsBaseMain         = item.IsBaseMain,
                            SecondaryAfterBase = item.SecondaryAfterBase,
                            Styles             = item.Styles
                        };

                        if (!string.IsNullOrWhiteSpace(item.Align) && XmlGlyphAlign.TryParse(item.Align, out var autoAlign))
                            autoDef.Align = autoAlign.Value;

                        if (!string.IsNullOrWhiteSpace(item.AlignPoints))
                            autoDef.AlignPoints = XmlGlyphAlignPoint.ParseArray(item.AlignPoints);

                        var applicableList = new List<XmlAutoCompoundApplicable>();

                        if (!string.IsNullOrWhiteSpace(item.ApplicableGroups)) {
                            foreach (var token in item.ApplicableGroups.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) {
                                if (XmlAutoCompoundApplicableGroup.TryParse(token, out var parsedGroup))
                                    applicableList.Add(new XmlAutoCompoundApplicableGroup(parsedGroup.Value));
                            }
                        }

                        if (!string.IsNullOrEmpty(item.ApplicableChars))
                            applicableList.Add(new XmlAutoCompoundApplicableChars { Chars = item.ApplicableChars });

                        autoDef.Applicable = [.. applicableList];
                        defs.Add((autoDef, null));

                        break;
                    }

                    case GlyphDefinitionType.UNDERLINE: {
                        if (item.Lines.Count == 0)
                            continue;

                        var ul = new XmlUnderlineGlyphDef {
                            File         = item.FilePath ?? string.Empty,
                            Baseline     = item.Baseline,
                            AboveLetters = item.AboveLetters
                        };

                        if (!string.IsNullOrWhiteSpace(item.Mask) && XmlGlyphMask.TryParse(item.Mask, out var ulMask))
                            ul.Mask = ulMask.Value;

                        defs.Add((ul, [.. item.Lines]));

                        break;
                    }

                    case GlyphDefinitionType.STRIKETHROUGH: {
                        if (item.Lines.Count == 0)
                            continue;

                        var st = new XmlStrikethroughGlyphDef {
                            File         = item.FilePath ?? string.Empty,
                            Baseline     = item.Baseline,
                            AboveLetters = item.AboveLetters
                        };

                        if (!string.IsNullOrWhiteSpace(item.Mask) && XmlGlyphMask.TryParse(item.Mask, out var stMask))
                            st.Mask = stMask.Value;

                        defs.Add((st, [.. item.Lines]));

                        break;
                    }
                }
            }

            return NKFontSerializer.DeserializeXml(xmlConfig, defs, true);
        }
        catch {
            return null;
        }
    }

    private static string EscapeSymbol(string symbol) {
        if (symbol.Length == 1) {
            return symbol[0] switch {
                '&'  => "\\x26",
                '<'  => "\\x3c",
                '>'  => "\\x3e",
                '"'  => "\\x22",
                '\\' => "\\\\",
                _    => symbol
            };
        }

        return symbol;
    }

    private static string UnescapeSymbol(string symbol) {
        if (char.TryParseEsc(symbol, out var c))
            return c.ToString();

        return symbol;
    }

    private static string SecurityElementEscape(string text) =>
        text
            .Replace("&",  "&amp;")
            .Replace("<",  "&lt;")
            .Replace(">",  "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'",  "&apos;");
}