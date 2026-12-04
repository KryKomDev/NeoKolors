// NeoKolors
// Copyright (c) KryKom 2026

using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using NeoKolors.Common;
using NeoKolors.Extensions;
using NeoKolors.Tui.Fonts.Xml;
using NeoKolors.Tui.Fonts.Xml.V3;
using OneOf;
using OneOf.Types;

namespace NeoKolors.Tui.Fonts;

public static partial class NKFontSerializer {
    internal static readonly FontSerializerLogger LOGGER = new();

    private static readonly HttpClient HTTP = new();

    private const string MANIFEST_FILE_NAME = "manifest.nkfont";
    private const string CONFIG_FILE_NAME   = "conf.nkfc";
    private const string MAP_FILE_NAME      = "map.nkfm";

    /// <summary>
    ///     Reads an embedded font resource from the specified assembly and deserializes it into an
    ///     NKFont.
    ///     Supports both binary (NKFB) and legacy XML ZIP archive formats.
    /// </summary>
    public static NKFont? ReadEmbedded(string path, Assembly assembly) {
        using var stream = assembly.GetManifestResourceStream(path);

        if (stream == null) {
            LOGGER.Error("Could not find embedded font '{0}'.", path);

            return null;
        }

        if (!stream.CanSeek)
            return DeserializeXmlArchive(stream);

        var startPos = stream.Position;

        if (stream.Length < 4)
            return DeserializeXmlArchive(stream);

        var buffer = new byte[4];
        var read   = stream.Read(buffer, 0, 4);
        stream.Position = startPos;

        if (read != 4)
            return DeserializeXmlArchive(stream);

        var magic = (uint)(buffer[0] | (buffer[1] << 8) | (buffer[2] << 16) | (buffer[3] << 24));

        return magic == BINARY_MAGIC
            ? DeserializeBinary(stream)
            : DeserializeXmlArchive(stream);
    }

    /// <summary>
    ///     Reads an embedded font resource from the specified assembly and deserializes it into an
    ///     NKFont.
    /// </summary>
    public static NKFont? ReadEmbedded<TAssemblyType>(string path) => ReadEmbedded(path, typeof(TAssemblyType).Assembly);

    internal static NKFont? ReadInternal(string name) {
        try {
            var assembly = Assembly.Load("NeoKolors.Tui.Fonts.Assets");

            return ReadEmbedded($"NeoKolors.Tui.Fonts.Assets.{name}.nkf", assembly);
        }
        catch (Exception ex) {
            LOGGER.Error($"Failed to load built-in font assembly 'NeoKolors.Tui.Fonts.Assets': {ex.Message}");

            return null;
        }
    }

    /// <summary>
    ///     Deserializes an NKFont object from the specified XML resource path. The path can
    ///     reference
    ///     a local file or a remote resource accessible via HTTP/HTTPS.
    /// </summary>
    /// <param name="path">
    ///     The path to the XML resource containing font data. It can be a file path
    ///     or a URI.
    /// </param>
    /// <returns>
    ///     An <see cref="NKFont" /> object deserialized from the XML resource, or null if the
    ///     deserialization
    ///     fails.
    /// </returns>
    public static NKFont? DeserializeXml(string path) => DeserializeXmlAsync(path).Result;

    /// <summary>
    ///     Deserializes an NKFont object from the specified path asynchronously.
    ///     The path can reference a file, a directory, or a URI.
    /// </summary>
    /// <param name="path">
    ///     The path or URI to the font resource. Can be a local path or a remote
    ///     URL.
    /// </param>
    /// <returns>
    ///     A task representing the asynchronous operation. The task result is an
    ///     <see cref="NKFont" /> object
    ///     deserialized from the specified path or null if deserialization fails.
    /// </returns>
    public static async Task<NKFont?> DeserializeXmlAsync(string path) {
        if (!Uri.TryCreate(path, UriKind.RelativeOrAbsolute, out var uri)) {
            LOGGER.Error($"Cannot resolve path format '{path}'.");

            return null;
        }

        string? localPath = null;
        var     isWeb     = false;

        if (uri.IsAbsoluteUri) {
            if (uri.IsFile)
                localPath = uri.LocalPath;
            else if (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                isWeb = true;
        }
        else {
            localPath = path;
        }

        if (localPath != null) {
            if (Directory.Exists(localPath)) {
                LOGGER.Info($"Deserializing unpackaged XML-based font from '{localPath}'.");

                return await DeserializeXmlDir(localPath);
            }

            if (File.Exists(localPath)) {
                var ext = Path.GetExtension(localPath);

                if (ext.Equals(".xml",    StringComparison.OrdinalIgnoreCase) ||
                    ext.Equals(".nkfont", StringComparison.OrdinalIgnoreCase)) {
                    var parentDir = Path.GetDirectoryName(localPath);

                    LOGGER.Error(
                        $"Cannot compile '{localPath}': expected a font directory or '.zip' archive. " +
                        $"Pass the font directory '{parentDir}' instead of '{Path.GetFileName(localPath)}'."
                    );

                    return null;
                }

                LOGGER.Info($"Deserializing archived XML-based font from '{localPath}'.");
                await using Stream fileStream = File.OpenRead(localPath);

                return await DeserializeXmlArchiveAsync(fileStream, Path.GetFileName(localPath));
            }
        }
        else if (isWeb) {
            LOGGER.Info($"Deserializing packaged XML-based font from web URI '{uri}'.");
            await using var webStream = await HTTP.GetStreamAsync(uri);

            return await DeserializeXmlArchiveAsync(webStream, uri.ToString());
        }

        LOGGER.Error($"Cannot resolve path '{path}': target directory or archive does not exist.");

        return null;
    }

    /// <summary>
    ///     Deserializes an NKFont object from the specified XML archive stream.
    ///     The archive is expected to contain the necessary font configuration, glyph definitions,
    ///     and related resources.
    /// </summary>
    /// <param name="archive">
    ///     A stream representing the XML archive containing font data and
    ///     metadata.
    /// </param>
    /// <returns>
    ///     An <see cref="NKFont" /> object constructed from the contents of the archive, or
    ///     <c>null</c> if
    ///     deserialization fails.
    /// </returns>
    public static NKFont? DeserializeXmlArchive(Stream archive) => DeserializeXmlArchiveAsync(archive).Result;

    /// <summary>
    ///     Deserializes an NKFont object asynchronously from the provided stream containing a font
    ///     archive in XML format.
    /// </summary>
    /// <param name="archive">The stream containing the XML-based font archive to deserialize.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation. The task result contains an
    ///     <see cref="NKFont" />
    ///     object if deserialization succeeds; otherwise, null if the required entries in the
    ///     archive are missing or an
    ///     error occurs.
    /// </returns>
    public static Task<NKFont?> DeserializeXmlArchiveAsync(Stream archive) => DeserializeXmlArchiveAsync(archive, "archive.zip");

    private static async Task<NKFont?> DeserializeXmlArchiveAsync(Stream archive, string archiveName) {
        ZipArchive zip;

        try {
            zip = new ZipArchive(archive);
        }
        catch (Exception ex) when (ex is InvalidDataException or ArgumentException) {
            LOGGER.Error($"Cannot read font archive '{archiveName}': {ex.Message}");

            return null;
        }

        using var disposeZip = zip;

        ZipArchiveEntry? configEntry;
        ZipArchiveEntry? mapEntry;
        string           configName;
        string           mapName;

        var manifestEntry = zip.GetEntry(MANIFEST_FILE_NAME);

        if (manifestEntry != null) {
            await using var manifestStream = manifestEntry.Open();
            var             manifest       = await DeserializeManifestAsync(manifestStream, $"{archiveName}/{MANIFEST_FILE_NAME}");

            configName  = manifest.Config;
            mapName     = manifest.Map;
            configEntry = zip.GetEntry(configName);
            mapEntry    = zip.GetEntry(mapName);
        }
        else {
            configName  = CONFIG_FILE_NAME;
            mapName     = MAP_FILE_NAME;
            configEntry = zip.GetEntry(configName);
            mapEntry    = zip.GetEntry(mapName);
        }

        if (configEntry == null) {
            LOGGER.Error($"{archiveName}: Font config entry '{configName}' does not exist in archive.");

            return null;
        }

        if (mapEntry == null) {
            LOGGER.Error($"{archiveName}: Font map entry '{mapName}' does not exist in archive.");

            return null;
        }

        var errorsBefore = DeserializationContext.Current?.Errors.Count ?? 0;

        XmlFontConfig config;

        await using (var configStream = configEntry.Open()) {
            config = await DeserializeConfigAsync(configStream, configEntry.FullName);
        }

        if (config.FontSpacing is null) {
            LOGGER.Error($"{configEntry.FullName}: Missing required spacing configuration (<Monospace> or <Variable>).");

            return null;
        }

        config.Defaults ??= new XmlDefaultFontConfig();

        if (!string.IsNullOrEmpty(config.LicenseFile)) {
            var licenseEntry = zip.GetEntry(config.LicenseFile.Replace('\\', '/'));

            if (licenseEntry == null)

                // Try case-insensitive lookup
                foreach (var entry in zip.Entries)
                    if (entry.FullName.Replace('\\', '/').Equals(config.LicenseFile.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase)) {
                        licenseEntry = entry;

                        break;
                    }

            if (licenseEntry != null) {
                await using var stream = licenseEntry.Open();
                using var       reader = new StreamReader(stream, Encoding.UTF8);
                config.LicenseContent = await reader.ReadToEndAsync();
            }
            else {
                LOGGER.Error($"{configEntry.FullName}: License file '{config.LicenseFile}' not found in archive '{archiveName}'.");
            }
        }

        XmlFontMap map;

        await using (var mapStream = mapEntry.Open()) {
            map = await DeserializeMapAsync(mapStream, mapEntry.FullName);
        }

        var glyphs     = new LoadedGlyphDef[map.Glyphs.Length];
        var loadFailed = false;

        for (var i = 0; i < map.Glyphs.Length; i++) {
            var glyph     = map.Glyphs[i];
            var mapIndex  = i + 1;
            var glyphDesc = DescribeGlyph(glyph, mapIndex, mapEntry.FullName);

            var (hasFileAttr, filePath) = GetGlyphFilePath(glyph);

            if (!hasFileAttr) {
                glyphs[i] = new LoadedGlyphDef(glyph, null, mapIndex, mapEntry.FullName);

                continue;
            }

            if (string.IsNullOrWhiteSpace(filePath)) {
                LOGGER.Error($"{glyphDesc}: Missing or empty 'File' attribute.");
                loadFailed = true;

                continue;
            }

            try {
                glyphs[i] = new LoadedGlyphDef(glyph, await LoadGlyphLines(zip, filePath, glyphDesc), mapIndex, mapEntry.FullName);
            }
            catch (FileNotFoundException) {
                loadFailed = true;
            }
            catch (Exception ex) {
                LOGGER.Error($"{glyphDesc}: Failed to read glyph entry '{filePath}': {ex.Message}");
                loadFailed = true;
            }
        }

        if (loadFailed || (DeserializationContext.Current?.Errors.Count ?? 0) > errorsBefore)
            return null;

        return AssembleFont(config, glyphs, configEntry.FullName);

        async Task<string[]> LoadGlyphLines(ZipArchive zipArchive, string filePath, string glyphDesc) {
            var normalizedPath = filePath.Replace('\\', '/');
            var entry          = zipArchive.GetEntry(normalizedPath) ?? zipArchive.GetEntry(filePath);

            if (entry == null)
                foreach (var e in zipArchive.Entries)
                    if (e.FullName.Replace('\\', '/').Equals(normalizedPath, StringComparison.OrdinalIgnoreCase)) {
                        entry = e;

                        break;
                    }

            if (entry != null) {
                await using var stream = entry.Open();
                using var       reader = new StreamReader(stream, Encoding.UTF8);
                var             text   = await reader.ReadToEndAsync();

                return text.Split(["\r\n", "\r", "\n"], StringSplitOptions.None);
            }

            LOGGER.Error($"{glyphDesc}: Glyph file '{filePath}' was not found inside archive '{archiveName}'.");

            throw new FileNotFoundException(filePath);
        }
    }

    /// <summary>
    ///     Deserializes an NKFont object from a directory containing XML font resources.
    ///     The directory must include a manifest file or the default config and map files.
    /// </summary>
    /// <param name="path">The path to the directory containing the font resources.</param>
    /// <returns>
    ///     An <see cref="NKFont" /> object deserialized from the directory, or null if
    ///     deserialization fails.
    /// </returns>
    private static async Task<NKFont?> DeserializeXmlDir(string path) {
        var manifestPath = Path.Combine(path, MANIFEST_FILE_NAME);

        string configPath;
        string mapPath;

        if (File.Exists(manifestPath)) {
            await using var manifestStream = File.OpenRead(manifestPath);

            var manifest = await DeserializeManifestAsync(manifestStream, MANIFEST_FILE_NAME);

            configPath = Path.IsPathRooted(manifest.Config) ? manifest.Config : Path.Combine(path, manifest.Config);
            mapPath    = Path.IsPathRooted(manifest.Map) ? manifest.Map : Path.Combine(path,       manifest.Map);
        }
        else {
            configPath = Path.Combine(path, CONFIG_FILE_NAME);
            mapPath    = Path.Combine(path, MAP_FILE_NAME);
        }

        if (!File.Exists(configPath)) {
            LOGGER.Error($"The font config file '{configPath}' does not exist.");

            return null;
        }

        if (!File.Exists(mapPath)) {
            LOGGER.Error($"The font map file '{mapPath}' does not exist.");

            return null;
        }

        var configDisplay = Path.GetRelativePath(path, configPath);
        var mapDisplay    = Path.GetRelativePath(path, mapPath);
        var errorsBefore  = DeserializationContext.Current?.Errors.Count ?? 0;

        XmlFontConfig config;

        await using (var configStream = File.OpenRead(configPath)) {
            config = await DeserializeConfigAsync(configStream, configDisplay);
        }

        if (config.FontSpacing is null) {
            LOGGER.Error($"{configDisplay}: Missing required spacing configuration (<Monospace> or <Variable>).");

            return null;
        }

        config.Defaults ??= new XmlDefaultFontConfig();

        if (!string.IsNullOrEmpty(config.LicenseFile)) {
            var licensePath = Path.IsPathRooted(config.LicenseFile) ? config.LicenseFile : Path.Combine(path, config.LicenseFile);

            if (File.Exists(licensePath))
                config.LicenseContent = await File.ReadAllTextAsync(licensePath);
            else
                LOGGER.Error($"{configDisplay}: License file '{config.LicenseFile}' not found (resolved path: '{licensePath}').");
        }

        XmlFontMap map;

        await using (var mapStream = File.OpenRead(mapPath)) {
            map = await DeserializeMapAsync(mapStream, mapDisplay);
        }

        var glyphs     = new LoadedGlyphDef[map.Glyphs.Length];
        var loadFailed = false;

        for (var i = 0; i < map.Glyphs.Length; i++) {
            var glyph     = map.Glyphs[i];
            var mapIndex  = i + 1;
            var glyphDesc = DescribeGlyph(glyph, mapIndex, mapDisplay);

            var (hasFileAttr, filePath) = GetGlyphFilePath(glyph);

            if (!hasFileAttr) {
                glyphs[i] = new LoadedGlyphDef(glyph, null, mapIndex, mapDisplay);

                continue;
            }

            if (string.IsNullOrWhiteSpace(filePath)) {
                LOGGER.Error($"{glyphDesc}: Missing or empty 'File' attribute.");
                loadFailed = true;

                continue;
            }

            var glyphPath = Path.IsPathRooted(filePath) ? filePath : Path.Combine(path, filePath);

            if (!File.Exists(glyphPath)) {
                LOGGER.Error($"{glyphDesc}: Glyph file '{filePath}' not found (resolved path: '{glyphPath}').");
                loadFailed = true;

                continue;
            }

            try {
                glyphs[i] = new LoadedGlyphDef(glyph, await File.ReadAllLinesAsync(glyphPath), mapIndex, mapDisplay);
            }
            catch (Exception ex) {
                LOGGER.Error($"{glyphDesc}: Failed to read glyph file '{filePath}': {ex.Message}");
                loadFailed = true;
            }
        }

        if (loadFailed || (DeserializationContext.Current?.Errors.Count ?? 0) > errorsBefore)
            return null;

        return AssembleFont(config, glyphs, configDisplay);
    }

    private static (bool HasFileAttr, string? FilePath) GetGlyphFilePath(XmlGlyphDef glyph) {
        return glyph switch {
            XmlComponentGlyphDef c     => (true, c.File),
            XmlLigatureGlyphDef l      => (true, l.File),
            XmlUnderlineGlyphDef u     => (true, u.File),
            XmlStrikethroughGlyphDef s => (true, s.File),
            _                          => (false, null)
        };
    }

    private static string FormatSymbol(NKGlyphSymbol symbol) => symbol.IsSimple ? FormatChar(symbol.SimpleSymbol) : symbol.LigatureSymbol;

    private static string FormatChar(char c) {
        if (c == ' ')
            return "<space>";

        if (char.IsControl(c))
            return $"\\u{(int)c:X4}";

        return c.ToString();
    }

    private static string DescribeGlyph(XmlGlyphDef def, int mapIndex, string? mapFile = null) {
        var entryTag = string.IsNullOrEmpty(mapFile) ? $"entry #{mapIndex}" : $"{mapFile} entry #{mapIndex}";

        return def switch {
            XmlComponentGlyphDef c => BuildGlyphDescription(
                "Component",
                FormatChar(c.Symbol),
                c.IsIdDefined && c.Id != c.Symbol.ToString() ? c.Id : null,
                c.File,
                entryTag
            ),
            XmlLigatureGlyphDef l => BuildGlyphDescription(
                "Ligature",
                l.Symbol,
                l.IsIdDefined && l.Id != l.Symbol ? l.Id : null,
                l.File,
                entryTag
            ),
            XmlCompoundGlyphDef cpd    => BuildCompoundDescription(cpd, entryTag),
            XmlAutoCompoundGlyphDef ac => $"AutoCompound symbol='{FormatChar(ac.Symbol)}' base='{ac.Base}' [{entryTag}]",
            XmlUnderlineGlyphDef u     => $"Underline file='{u.File     ?? "<missing>"}' [{entryTag}]",
            XmlStrikethroughGlyphDef s => $"Strikethrough file='{s.File ?? "<missing>"}' [{entryTag}]",
            _                          => $"{def.GetType().Name} [{entryTag}]"
        };

        static string BuildGlyphDescription(string kind, string? symbol, string? id, string? file, string entryTag) {
            var parts = new List<string>(3) { $"symbol='{(string.IsNullOrEmpty(symbol) ? "<empty>" : symbol)}'" };

            if (!string.IsNullOrEmpty(id))
                parts.Add($"id='{id}'");

            if (!string.IsNullOrEmpty(file))
                parts.Add($"file='{file}'");

            return $"{kind} ({string.Join(", ", parts)}) [{entryTag}]";
        }

        static string BuildCompoundDescription(XmlCompoundGlyphDef cpd, string entryTag) {
            var parts = new List<string>(4) { $"symbol='{FormatChar(cpd.Symbol)}'" };

            if (cpd.IsIdDefined && cpd.Id != cpd.Symbol.ToString())
                parts.Add($"id='{cpd.Id}'");

            parts.Add($"main='{(string.IsNullOrEmpty(cpd.Main) ? "<missing>" : cpd.Main)}'");
            parts.Add($"secondary='{(string.IsNullOrEmpty(cpd.Secondary) ? "<missing>" : cpd.Secondary)}'");

            return $"Compound ({string.Join(", ", parts)}) [{entryTag}]";
        }
    }

    private static string DescribeNode(GlyphDefNode node) => DescribeGlyph(node.Def, node.MapIndex, node.MapFile);

    private static bool TryRegisterGlyphNode(
        GlyphDefNode                            node,
        string?                                 id,
        bool                                    isIdDefined,
        NKGlyphSymbol                           symbol,
        Dictionary<NKGlyphSymbol, GlyphDefNode> symbolTable,
        Dictionary<string, GlyphDefNode>        idTable
    ) {
        if (isIdDefined && !string.IsNullOrEmpty(id))
            if (!idTable.TryAdd(id, node)) {
                var existing = idTable[id];

                LOGGER.Error(
                    $"{DescribeNode(node)}: Duplicate glyph ID '{id}'; " +
                    $"already defined by {DescribeNode(existing)}."
                );

                return false;
            }

        if (!symbolTable.TryAdd(symbol, node)) {
            var existing = symbolTable[symbol];

            LOGGER.Error(
                $"{DescribeNode(node)}: Duplicate glyph symbol '{FormatSymbol(symbol)}' (styles: {symbol.Styles.Styles}); " +
                $"already defined by {DescribeNode(existing)}."
            );

            return false;
        }

        return true;
    }

    /// <summary>
    ///     Combines the specified font configuration and glyph definitions into a single NKFont
    ///     object.
    /// </summary>
    /// <param name="config">The configuration for the font, specifying metadata and settings.</param>
    /// <param name="glyphDefs">
    ///     An array of loaded glyph definitions with their corresponding line data and source
    ///     location.
    /// </param>
    /// <param name="ignoreErrors">Compiles the font even if errors are encountered.</param>
    /// <returns>
    ///     An <see cref="NKFont" /> object constructed from the provided configuration and glyphs,
    ///     or null if the
    ///     assembly fails.
    /// </returns>
    /// <summary>
    ///     Compiles an in-memory XML font configuration and glyph definitions into an
    ///     <see cref="NKFont" />.
    /// </summary>
    public static NKFont? DeserializeXml(
        XmlFontConfig                                            config,
        IReadOnlyList<(XmlGlyphDef Definition, string[]? Lines)> glyphDefs,
        bool                                                     ignoreErrors = false
    ) {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(glyphDefs);

        config.Defaults ??= new XmlDefaultFontConfig();
        var loaded = new LoadedGlyphDef[glyphDefs.Count];

        for (var i = 0; i < glyphDefs.Count; i++)
            loaded[i] = new LoadedGlyphDef(glyphDefs[i].Definition, glyphDefs[i].Lines, i + 1, "memory");

        return AssembleFont(config, loaded, config.Name, ignoreErrors);
    }

    private static NKFont? AssembleFont(
        XmlFontConfig    config,
        LoadedGlyphDef[] glyphDefs,
        string           configDisplay,
        bool             ignoreErrors = false
    ) {
        // see Docs/Eng/Fonts/Xml/Xml-Font-Compilation.md
        // here starts stage 2

        // stage 2 step 1
        Dictionary<NKGlyphSymbol, GlyphDefNode> symbolTable = new();
        Dictionary<string, GlyphDefNode>        idTable     = new();

        NKGlyph? underlineGlyph     = null;
        NKGlyph? strikethroughGlyph = null;
        var      underlineAbove     = false;
        var      strikethroughAbove = false;

        // stage 2 steps 2 and 3
        for (var i = 0; i < glyphDefs.Length; i++) {
            var g = glyphDefs[i];

            switch (g.Def) {
                case XmlComponentGlyphDef component: {
                    var node   = new GlyphDefNode(component, g.Lines, g.MapIndex, g.MapFile);
                    var symbol = NKGlyphSymbol.Simple(component.Symbol, (NKStyle)component.Styles);

                    if (!TryRegisterGlyphNode(node, component.Id, component.IsIdDefined, symbol, symbolTable, idTable) && !ignoreErrors)
                        return null;

                    break;
                }
                case XmlCompoundGlyphDef compound: {
                    var node   = new GlyphDefNode(compound, g.Lines, g.MapIndex, g.MapFile);
                    var symbol = NKGlyphSymbol.Simple(compound.Symbol, (NKStyle)compound.Styles);

                    if (!TryRegisterGlyphNode(node, compound.Id, compound.IsIdDefined, symbol, symbolTable, idTable) && !ignoreErrors)
                        return null;

                    break;
                }
                case XmlLigatureGlyphDef ligature: {
                    var node   = new GlyphDefNode(ligature, g.Lines, g.MapIndex, g.MapFile);
                    var symbol = NKGlyphSymbol.Ligature(ligature.Symbol, (NKStyle)ligature.Styles);

                    if (!TryRegisterGlyphNode(node, ligature.Id, ligature.IsIdDefined, symbol, symbolTable, idTable) && !ignoreErrors)
                        return null;

                    break;
                }
                case XmlAutoCompoundGlyphDef autoCompound: {
                    var baseSymbol = autoCompound.Symbol;
                    var defDesc    = DescribeGlyph(autoCompound, g.MapIndex, g.MapFile);

                    foreach (var applicable in autoCompound.Applicable)
                    foreach (var c in applicable.ApplicableChars) {
                        var symbolString = (autoCompound.SecondaryAfterBase
                                ? $"{char.ToCombining(baseSymbol)}{c}"
                                : $"{c}{char.ToCombining(baseSymbol)}")
                            .Normalize(NormalizationForm.FormC);

                        if (symbolString.Length != 1) {
                            if (ignoreErrors)
                                continue;

                            LOGGER.Error(
                                $"{defDesc}: Composed symbol '{symbolString}' (combining '{FormatChar(baseSymbol)}' with '{FormatChar(c)}') " +
                                $"does not normalize to a single character."
                            );

                            return null;
                        }

                        var symbolChar = symbolString[0];

                        var baseGlyph  = autoCompound.IsBaseMain ? autoCompound.Base : c.ToString();
                        var addedGlyph = autoCompound.IsBaseMain ? c.ToString() : autoCompound.Base;

                        var compound = new XmlCompoundGlyphDef(
                            symbolChar,
                            autoCompound.Align,
                            autoCompound.Styles,
                            baseGlyph,
                            addedGlyph
                        );

                        var symbol = NKGlyphSymbol.Simple(symbolChar, (NKStyle)autoCompound.Styles);
                        var node   = new GlyphDefNode(compound, g.Lines, g.MapIndex, g.MapFile);

                        if (!symbolTable.TryAdd(symbol, node)) {
                            if (ignoreErrors)
                                continue;

                            var existing = symbolTable[symbol];

                            LOGGER.Error(
                                $"{defDesc}: Generated duplicate glyph symbol '{FormatSymbol(symbol)}'; " +
                                $"already defined by {DescribeNode(existing)}."
                            );

                            return null;
                        }
                    }

                    break;
                }
                case XmlUnderlineGlyphDef underline: {
                    var r = CompileEffectGlyph(
                        g.Lines,
                        underline.Baseline,
                        underline.Mask ?? config.Defaults?.Mask ?? new XmlGlyphMask()
                    );

                    if (r.IsT1) {
                        if (ignoreErrors)
                            break;

                        LOGGER.Error($"{DescribeGlyph(underline, g.MapIndex, g.MapFile)}: {r.AsT1.Value}");

                        return null;
                    }

                    underlineGlyph = r.AsT0.Value;
                    underlineAbove = underline.AboveLetters;

                    break;
                }
                case XmlStrikethroughGlyphDef strikethrough: {
                    var r = CompileEffectGlyph(
                        g.Lines,
                        strikethrough.Baseline,
                        strikethrough.Mask ?? config.Defaults?.Mask ?? new XmlGlyphMask()
                    );

                    if (r.IsT1) {
                        if (ignoreErrors)
                            break;

                        LOGGER.Error($"{DescribeGlyph(strikethrough, g.MapIndex, g.MapFile)}: {r.AsT1.Value}");

                        return null;
                    }

                    strikethroughGlyph = r.AsT0.Value;
                    strikethroughAbove = strikethrough.AboveLetters;

                    break;
                }
            }
        }

        // stage 2 step 4
        var resolutionStack = new List<GlyphDefNode>(8);

        foreach (var g in symbolTable) {
            var node = g.Value;

            if (node.State == GlyphDefNodeState.PROCESSED)
                continue;

            var res = ResolveGlyph(config, node, symbolTable, idTable, resolutionStack);

            if (res.IsT1) {
                if (ignoreErrors) {
                    LOGGER.Warn(res.AsT1.Value);

                    continue;
                }

                LOGGER.Error(res.AsT1.Value);

                return null;
            }

            node.Glyph = res.AsT0.Value;
            node.State = GlyphDefNodeState.PROCESSED;
        }

        var glyphs = new Dictionary<NKGlyphSymbol, NKGlyph>();

        foreach (var g in symbolTable) {
            var gl = g.Value.Glyph;

            if (gl is null) {
                if (ignoreErrors)
                    continue;

                LOGGER.Crit($"{DescribeNode(g.Value)}: Glyph '{FormatSymbol(g.Key)}' remained uncompiled after resolution.");

                return null;
            }

            glyphs.Add(g.Key, gl);
        }

        try {
            return new NKFont(
                CreateFontInfo(config),
                glyphs,
                null,
                strikethroughGlyph,
                strikethroughAbove,
                underlineGlyph,
                underlineAbove
            );
        }
        catch (FontSerializerException ex) {
            LOGGER.Error($"{configDisplay}: {ex.Message}");

            return null;
        }
    }

    private static OneOf<Success<NKGlyph>, Error<string>> ResolveGlyph(
        XmlFontConfig                           config,
        GlyphDefNode                            node,
        Dictionary<NKGlyphSymbol, GlyphDefNode> symbolTable,
        Dictionary<string, GlyphDefNode>        idTable,
        List<GlyphDefNode>                      callStack
    ) {
        if (node.State == GlyphDefNodeState.VISITING) {
            var cycleStart = callStack.IndexOf(node);

            var cycleChain = cycleStart >= 0
                ? callStack.Skip(cycleStart).Append(node).Select(DescribeNode)
                : [DescribeNode(node)];

            return new Error<string>($"Cyclic glyph reference detected: {string.Join(" -> ", cycleChain)}.");
        }

        if (node.State == GlyphDefNodeState.PROCESSED)
            return new Success<NKGlyph>(node.Glyph!);

        node.State = GlyphDefNodeState.VISITING;
        callStack.Add(node);

        try {
            var nodeDesc = DescribeNode(node);

            switch (node.Def) {
                case XmlComponentGlyphDef component: {
                    var r = CompileGlyph(
                        config,
                        node.Lines,
                        component.Mask,
                        component.AlignPoints,
                        component.AlignPointMarkers ?? config.Defaults?.AlignPointMarkers ?? [],
                        component.AlignPointReplace,
                        component.Baseline
                    );

                    if (r.IsT1)
                        return new Error<string>($"{nodeDesc}: {r.AsT1.Value}");

                    foreach (var w in r.AsT0.Value.Warnings)
                        LOGGER.Warn($"{nodeDesc}: {w}");

                    node.Glyph = r.AsT0.Value.Glyph;

                    break;
                }
                case XmlLigatureGlyphDef ligature: {
                    var r = CompileGlyph(
                        config,
                        node.Lines,
                        ligature.Mask,
                        ligature.AlignPoints,
                        ligature.AlignPointMarkers ?? config.Defaults?.AlignPointMarkers ?? [],
                        ligature.AlignPointReplace,
                        ligature.Baseline
                    );

                    if (r.IsT1)
                        return new Error<string>($"{nodeDesc}: {r.AsT1.Value}");

                    foreach (var w in r.AsT0.Value.Warnings)
                        LOGGER.Warn($"{nodeDesc}: {w}");

                    node.Glyph = r.AsT0.Value.Glyph;

                    break;
                }
                case XmlCompoundGlyphDef compound: {
                    if (string.IsNullOrWhiteSpace(compound.Main))
                        return new Error<string>($"{nodeDesc}: Missing required 'Main' glyph reference.");

                    if (string.IsNullOrWhiteSpace(compound.Secondary))
                        return new Error<string>($"{nodeDesc}: Missing required 'Secondary' glyph reference.");

                    var mr = ResolveReference(compound.Main, compound.Styles, symbolTable, idTable);

                    if (mr.IsT1)
                        return new Error<string>(
                            $"{nodeDesc}: Unresolved 'Main' reference '{compound.Main}' (styles: {compound.Styles})."
                        );

                    var sr = ResolveReference(compound.Secondary, compound.Styles, symbolTable, idTable);

                    if (sr.IsT1)
                        return new Error<string>(
                            $"{nodeDesc}: Unresolved 'Secondary' reference '{compound.Secondary}' (styles: {compound.Styles})."
                        );

                    var mainNode      = mr.AsT0.Value;
                    var secondaryNode = sr.AsT0.Value;

                    var main = ResolveGlyph(config, mainNode, symbolTable, idTable, callStack);

                    if (main.IsT1)
                        return main.AsT1;

                    var secondary = ResolveGlyph(config, secondaryNode, symbolTable, idTable, callStack);

                    if (secondary.IsT1)
                        return secondary.AsT1;

                    var res = CompileCompoundGlyph(
                        node,
                        mainNode,
                        main.AsT0.Value,
                        secondaryNode,
                        secondary.AsT0.Value,
                        compound.Align ?? config.Defaults?.Align ?? new XmlGlyphAlign(XmlGlyphAlignDirection.TOP)
                    );

                    if (res.IsT1)
                        return res.AsT1;

                    node.Glyph = res.AsT0.Value;

                    break;
                }
                default: {
                    return new Error<string>($"{nodeDesc}: Unsupported glyph definition type '{node.Def.GetType().Name}'.");
                }
            }

            node.State = GlyphDefNodeState.PROCESSED;

            return new Success<NKGlyph>(node.Glyph!);
        }
        finally {
            callStack.RemoveAt(callStack.Count - 1);
        }
    }

    private static OneOf<Success<(NKGlyph Glyph, string[] Warnings)>, Error<string>> CompileGlyph(
        XmlFontConfig              config,
        string[]?                  lines,
        XmlGlyphMask?              mask,
        XmlGlyphAlignPoint[]       alignPoints,
        char[]                     alignPointMarkers,
        XmlGlyphAlignPointReplace? alignPointReplace,
        int                        baseline
    ) {
        if (lines == null)
            return new Error<string>("The glyph has no content (missing or empty 'File').");

        if (lines.Length == 0)
            return new Error<string>("Glyph file is empty (0 lines).");

        List<string> warns = [];

        var glyph = NKFontSerializerHelper.CreateFromLines(lines);

        var apr = alignPointReplace ?? config.Defaults?.AlignPointReplace ?? new XmlGlyphAlignPointReplace();

        var detectedAlignPoints = NKFontSerializerHelper.DetectAlignPoints(
            glyph,
            [.. alignPointMarkers],
            apr.Default,
            apr.CustomForg,
            apr.CustomBckg,
            apr.CustomPairs
        );

        var apc = new AlignPointCollection();

        foreach (var ap in alignPoints)
            apc.Add(new AlignPoint(ap.Id, ap.Position));

        foreach (var ap in detectedAlignPoints.AlignPoints)
            if (!apc.Add(ap))
                warns.Add(
                    $"Couldn't add align-point at {ap.Position}. " +
                    $"An align-point with the same ID ('{ap.Character}') already exists."
                );

        foreach (var ap in detectedAlignPoints.Failed)
            warns.Add(
                $"Couldn't add align-point at {ap.Position}. " +
                $"An align-point with the same ID ('{ap.Character}') already exists."
            );

        var m = mask ?? config.Defaults?.Mask ?? new XmlGlyphMask();

        NKFontSerializerHelper.Mask(
            glyph,
            m.SpaceConf,
            m.MapForg ?? [],
            m.MapBckg ?? []
        );

        var rr = NKFontSerializerHelper.Reduce(glyph);

        if (rr.IsT1)
            return new Error<string>("Glyph has no visible foreground content (all cells are empty or masked as background).");

        (glyph, var offset) = rr.AsT0.Value;

        foreach (var ap in apc)
            ap.SetPosition(ap.Position - offset);

        var bottomTrim  = lines.Length - offset.Y - glyph.GetLength(1);
        var newBaseline = baseline     - bottomTrim;

        return new Success<(NKGlyph Glyph, string[] Warnings)>(
            (
                new NKGlyph(glyph, newBaseline, apc),
                [.. warns]
            )
        );
    }

    private static OneOf<Success<NKGlyph>, Error<string>> CompileEffectGlyph(
        string[]?    lines,
        int          baseline,
        XmlGlyphMask mask
    ) {
        if (lines == null)
            return new Error<string>("Glyph has no content (missing or empty 'File').");

        if (lines.Length == 0)
            return new Error<string>("Glyph file is empty (0 lines).");

        var glyph = DeserializeXmlEffectPrepare(lines, mask);

        var result = NKFontSerializerHelper.Reduce(glyph);

        if (result.IsT1)
            return new Error<string>("Glyph has no visible foreground content (all cells are empty or masked as background).");

        var success     = result.AsT0.Value;
        var bottomTrim  = lines.Length - success.Offset.Y - success.Glyph.GetLength(1);
        var newBaseline = baseline     - bottomTrim;

        return new Success<NKGlyph>(new NKGlyph(success.Glyph, newBaseline));
    }

    private static GlyphCell[,] DeserializeXmlEffectPrepare(string[] lines, XmlGlyphMask mask) {
        var glyph = NKFontSerializerHelper.CreateFromLines(lines);
        NKFontSerializerHelper.Mask(glyph, mask.SpaceConf, mask.MapForg, mask.MapBckg);

        return glyph;
    }

    private static OneOf<Success<GlyphDefNode>, Error<string>> ResolveReference(
        string                                  @ref,
        NKTextStyles                            styles,
        Dictionary<NKGlyphSymbol, GlyphDefNode> symbolTable,
        Dictionary<string, GlyphDefNode>        idTable
    ) {
        // see Docs/Engineering/Fonts/Xml/Xml-Font-Compilation.md
        // section 2.1 Reference resolution

        if (idTable.TryGetValue(@ref, out var n))
            return new Success<GlyphDefNode>(n);

        if (@ref.Length == 1) {
            var refChar = @ref[0];

            if (symbolTable.TryGetValue(NKGlyphSymbol.Simple(refChar, (NKStyle)styles), out var s))
                return new Success<GlyphDefNode>(s);

            var matches = symbolTable
                .Where(kvp => kvp.Key.IsSimple && kvp.Key.SimpleSymbol == refChar)
                .ToList();

            return GetBestMatch(matches, styles);
        }
        else {
            if (symbolTable.TryGetValue(NKGlyphSymbol.Ligature(@ref, (NKStyle)styles), out var s))
                return new Success<GlyphDefNode>(s);

            var matches = symbolTable
                .Where(kvp => kvp.Key.IsLigature && kvp.Key.LigatureSymbol == @ref)
                .ToList();

            return GetBestMatch(matches, styles);
        }
    }

    private static OneOf<Success<GlyphDefNode>, Error<string>> GetBestMatch(
        List<KeyValuePair<NKGlyphSymbol, GlyphDefNode>> matches,
        NKTextStyles                                    styles
    ) {
        var           maxMatch = 0;
        GlyphDefNode? match    = null;

        foreach (var l in matches) {
            var mask  = ~(l.Key.Styles.Styles ^ styles);
            var score = Numeric.PopCount((byte)mask);

            if (score <= maxMatch)
                continue;

            maxMatch = score;
            match    = l.Value;
        }

        if (maxMatch == 0 && matches.Count > 0)
            return new Success<GlyphDefNode>(matches[0].Value);

        if (match is null)
            return new Error<string>("Could not resolve glyph reference.");

        return new Success<GlyphDefNode>(match);
    }

    private static OneOf<Success<NKGlyph>, Error<string>> CompileCompoundGlyph(
        GlyphDefNode   compoundNode,
        GlyphDefNode   mainNode,
        NKGlyph        main,
        GlyphDefNode   secondaryNode,
        NKGlyph        secondary,
        XmlGlyphAlign? align
    ) {
        var compoundDesc = DescribeNode(compoundNode);

        if (align is not { } a)
            return new Error<string>($"{compoundDesc}: Could not resolve glyph alignment (no 'Align' on compound or font defaults).");

        if (!a.IsDirection) {
            if (!main.AlignPoints.TryGetValue(a.Char, out _))
                return new Error<string>(
                    $"{compoundDesc}: Main glyph {DescribeNode(mainNode)} does not contain align point '{FormatChar(a.Char)}'."
                );

            if (!secondary.AlignPoints.TryGetValue(a.Char, out _))
                return new Error<string>(
                    $"{compoundDesc}: Secondary glyph {DescribeNode(secondaryNode)} does not contain align point '{FormatChar(a.Char)}'."
                );
        }

        var glyph = a.IsDirection
            ? NKGlyph.Combine(main, secondary, a.Direction)
            : NKGlyph.Combine(main, secondary, a.Char);

        if (glyph is null)
            return new Error<string>($"{compoundDesc}: Could not combine main and secondary glyphs using alignment '{a}'.");

        return new Success<NKGlyph>(glyph);
    }

    private static NKFontInfo CreateFontInfo(XmlFontConfig config) {
        return config.FontSpacing switch {
            XmlMonospacedFontConfig mono => new NKFontInfo(
                config.Name,
                config.Ligatures,
                config.Leading,
                config.LetterSpacing,
                mono.WordSpacing ?? mono.LetterWidth + config.LetterSpacing + 1,
                new NKFontMonospacedConfig(mono.LetterWidth, mono.LetterHeight, mono.AlignToGrid),
                config.Author,
                config.LicenseType,
                config.LicenseFile,
                config.LicenseContent
            ),
            XmlVariableFontConfig variable => new NKFontInfo(
                config.Name,
                config.Ligatures,
                config.Leading,
                config.LetterSpacing,
                variable.WordSpacing,
                new NKFontVariableConfig(variable.Kerning),
                config.Author,
                config.LicenseType,
                config.LicenseFile,
                config.LicenseContent
            ),
            _ => throw FontSerializerException.InvalidSpacingInfo()
        };
    }


    // ------------------------------------------------------------------------ //
    //                           XML DESERIALIZATION                            //
    // ------------------------------------------------------------------------ //


    private static XmlFontManifest DeserializeManifest(Stream content, string sourceName = MANIFEST_FILE_NAME) => Deserialize<XmlFontManifest>(content, sourceName, FontSerializerException.ManifestDeserializationFailed);

    private static XmlFontConfig DeserializeConfig(Stream content, string sourceName = CONFIG_FILE_NAME) => Deserialize<XmlFontConfig>(content, sourceName, FontSerializerException.ConfDeserializationFailed);

    private static XmlFontMap DeserializeMap(Stream content, string sourceName = MAP_FILE_NAME) => Deserialize<XmlFontMap>(content, sourceName, FontSerializerException.MapDeserializationFailed);

    private static ValueTask<XmlFontManifest> DeserializeManifestAsync(Stream content, string sourceName = MANIFEST_FILE_NAME) => DeserializeAsync<XmlFontManifest>(content, sourceName, FontSerializerException.ManifestDeserializationFailed);

    private static ValueTask<XmlFontConfig> DeserializeConfigAsync(Stream content, string sourceName = CONFIG_FILE_NAME) => DeserializeAsync<XmlFontConfig>(content, sourceName, FontSerializerException.ConfDeserializationFailed);

    private static ValueTask<XmlFontMap> DeserializeMapAsync(Stream content, string sourceName = MAP_FILE_NAME) => DeserializeAsync<XmlFontMap>(content, sourceName, FontSerializerException.MapDeserializationFailed);


    // --------------------------------------------------------------------------- //
    //                         HELPER METHODS AND CLASSES                          //
    // --------------------------------------------------------------------------- //


    /// <summary>
    ///     Deserializes an object of the specified flags <typeparamref name="TResult" /> from a
    ///     given XML stream.
    /// </summary>
    /// <typeparam name="TResult">The flags of the object to be deserialized.</typeparam>
    /// <param name="stream">The input stream containing the XML content to deserialize.</param>
    /// <param name="sourceName">Display file name used in error location reporting.</param>
    /// <param name="fail">Creates an exception in case of deserialization failure.</param>
    /// <returns>
    ///     An instance of <typeparamref name="TResult" /> deserialized from the provided
    ///     stream.
    /// </returns>
    private static TResult Deserialize<TResult>(Stream stream, string sourceName, Func<Exception> fail) {
        var serializer = new XmlSerializer(typeof(TResult));

        using var reader = new XmlIgnoreNamespaceReader(stream);

        try {
            using var _ = DeserializationContext.PushXmlReader(sourceName, reader);

            return (TResult)(serializer.Deserialize(reader) ?? throw fail());
        }
        catch (Exception ex) when (ex is not FontSerializerException) {
            throw CreateRichXmlParseException(sourceName, reader, ex);
        }
    }

    private static ValueTask<TResult> DeserializeAsync<TResult>(Stream stream, string sourceName, Func<Exception> fail) => new(Deserialize<TResult>(stream, sourceName, fail));

    private static FontSerializerException CreateRichXmlParseException(
        string                   sourceName,
        XmlIgnoreNamespaceReader reader,
        Exception                ex
    ) {
        var line   = reader.LineNumber;
        var column = reader.LinePosition;
        var detail = ex.Message;

        if (ex is XmlException xmlEx) {
            line   = xmlEx.LineNumber;
            column = xmlEx.LinePosition;
            detail = $"Invalid XML syntax: {xmlEx.Message}";
        }
        else if (ex is InvalidOperationException && ex.InnerException != null) {
            if (ex.InnerException is XmlException innerXml) {
                line   = innerXml.LineNumber;
                column = innerXml.LinePosition;
                detail = $"Invalid XML syntax: {innerXml.Message}";
            }
            else {
                detail = ex.InnerException.Message;
            }
        }

        var parseException = FontSerializerException.XmlParseError(sourceName, line, column, detail, ex);
        LOGGER.Error(parseException.Message);

        return parseException;
    }

    private class XmlIgnoreNamespaceReader : XmlTextReader {
        public XmlIgnoreNamespaceReader(Stream input) : base(input) { }

        public override string NamespaceURI => string.Empty;
    }

    private readonly record struct LoadedGlyphDef(XmlGlyphDef Def, string[]? Lines, int MapIndex, string MapFile);

    private class GlyphDefNode {
        public GlyphDefNodeState State    { get; set; }
        public XmlGlyphDef       Def      { get; }
        public string[]?         Lines    { get; }
        public int               MapIndex { get; }
        public string            MapFile  { get; }
        public NKGlyph?          Glyph    { get; set; }

        public GlyphDefNode(XmlGlyphDef def, string[]? lines, int mapIndex, string mapFile) {
            State    = GlyphDefNodeState.UNVISITED;
            Def      = def;
            Lines    = lines;
            MapIndex = mapIndex;
            MapFile  = mapFile;
            Glyph    = null;
        }
    }

    private enum GlyphDefNodeState {
        UNVISITED,
        VISITING,
        PROCESSED
    }
}