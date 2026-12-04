// NeoKolors
// Copyright (c) 2026 KryKom

namespace NeoKolors.Common;

/// <summary>
///     Resolves ANSI and extended console palette colors to their 24-bit RGB color
///     definitions.
///     Pre-populated with the standard ANSI 256-color palette (Windows Terminal Campbell
///     standard for 0..15,
///     6x6x6 color cube for 16..231, and 24-step grayscale ramp for 232..255).
///     Dynamically updatable via terminal OSC 4 queries (<c>NKConsole.GetColorsAsync</c>).
/// </summary>
public static class NKPaletteResolver {
    private static readonly uint[] PALETTE_RGB = new uint[256];

    static NKPaletteResolver() {
        ResetToDefaults();
    }

    /// <summary>
    ///     Resets all 256 palette color definitions to their standard defaults.
    /// </summary>
    public static void ResetToDefaults() {
        // Basic 16 ANSI colors (Campbell / Windows Terminal palette)
        PALETTE_RGB[0]  = 0x0c0c0c; // Black
        PALETTE_RGB[1]  = 0xc50f1f; // Dark Red
        PALETTE_RGB[2]  = 0x13a10e; // Dark Green
        PALETTE_RGB[3]  = 0xc19c00; // Dark Yellow
        PALETTE_RGB[4]  = 0x0037da; // Dark Blue
        PALETTE_RGB[5]  = 0x881798; // Dark Magenta
        PALETTE_RGB[6]  = 0x3a96dd; // Dark Cyan
        PALETTE_RGB[7]  = 0xcccccc; // Gray
        PALETTE_RGB[8]  = 0x767676; // Dark Gray
        PALETTE_RGB[9]  = 0xe74856; // Red
        PALETTE_RGB[10] = 0x16c60c; // Green
        PALETTE_RGB[11] = 0xf9f1a5; // Yellow
        PALETTE_RGB[12] = 0x3b78ff; // Blue
        PALETTE_RGB[13] = 0xb4009e; // Magenta
        PALETTE_RGB[14] = 0x61d6d6; // Cyan
        PALETTE_RGB[15] = 0xf2f2f2; // White

        // 6x6x6 RGB color cube (indices 16..231)
        for (var p = 16; p <= 231; p++) {
            var idx  = p - 16;
            var rIdx = idx     / 36;
            var gIdx = idx / 6 % 6;
            var bIdx = idx     % 6;

            var r = (byte)(rIdx == 0 ? 0 : 55 + rIdx * 40);
            var g = (byte)(gIdx == 0 ? 0 : 55 + gIdx * 40);
            var b = (byte)(bIdx == 0 ? 0 : 55 + bIdx * 40);

            PALETTE_RGB[p] = ((uint)r << 16) | ((uint)g << 8) | b;
        }

        // 24 grayscale ramp (indices 232..255)
        for (var p = 232; p <= 255; p++) {
            var v = (byte)(8 + (p - 232) * 10);
            PALETTE_RGB[p] = ((uint)v << 16) | ((uint)v << 8) | v;
        }
    }

    /// <summary>
    ///     Gets the resolved 24-bit RGB <see cref="NKColor" /> for the specified console palette
    ///     color.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NKColor GetRgb(NKConsoleColor color) => NKColor.FromRgb(PALETTE_RGB[(byte)color]);

    /// <summary>
    ///     Gets the resolved 24-bit RGB <see cref="NKColor" /> for the specified palette index
    ///     (0..255).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NKColor GetRgb(int paletteIndex) => NKColor.FromRgb(PALETTE_RGB[(byte)Math.Clamp(paletteIndex, 0, 255)]);

    /// <summary>
    ///     Gets the RGB color components for the specified console palette color.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static (byte R, byte G, byte B) GetRgbComponents(NKConsoleColor color) {
        var raw = PALETTE_RGB[(byte)color];

        return ((byte)(raw >> 16), (byte)(raw >> 8), (byte)raw);
    }

    /// <summary>
    ///     Gets the RGB color components for the specified palette index (0..255).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static (byte R, byte G, byte B) GetRgbComponents(int paletteIndex) {
        var raw = PALETTE_RGB[(byte)Math.Clamp(paletteIndex, 0, 255)];

        return ((byte)(raw >> 16), (byte)(raw >> 8), (byte)raw);
    }

    /// <summary>
    ///     Updates the RGB definition for a specific palette index using an explicit
    ///     <see cref="NKColor" />.
    /// </summary>
    public static void SetColor(int paletteIndex, NKColor rgbColor) {
        if (paletteIndex is >= 0 and < 256 && rgbColor.IsRgb)
            PALETTE_RGB[paletteIndex] = rgbColor.AsRgb;
    }

    /// <summary>
    ///     Updates the RGB definition for a specific palette index using a 24-bit RGB raw integer.
    /// </summary>
    public static void SetColor(int paletteIndex, uint rgb) {
        if (paletteIndex is >= 0 and < 256)
            PALETTE_RGB[paletteIndex] = rgb & 0x00ffffff;
    }

    /// <summary>
    ///     Updates the RGB definition for a specific console palette color.
    /// </summary>
    public static void SetColor(NKConsoleColor color, NKColor rgbColor) => SetColor((byte)color, rgbColor);

    /// <summary>
    ///     Updates the RGB definition for a specific console palette color using a 24-bit RGB raw
    ///     integer.
    /// </summary>
    public static void SetColor(NKConsoleColor color, uint rgb) => SetColor((byte)color, rgb);

    /// <summary>
    ///     Updates multiple palette definitions from queried terminal color values.
    /// </summary>
    public static void SetColors(IReadOnlyDictionary<int, NKColor> queriedColors) {
        if (queriedColors == null)
            return;

        foreach (var (idx, col) in queriedColors)
            SetColor(idx, col);
    }

    /// <summary>
    ///     Updates multiple palette definitions from queried terminal color values.
    /// </summary>
    public static void SetColors(IEnumerable<(int Index, uint Rgb)> queriedColors) {
        if (queriedColors == null)
            return;

        foreach (var (idx, rgb) in queriedColors)
            SetColor(idx, rgb);
    }

    /// <summary>
    ///     Updates multiple palette definitions from queried terminal color values.
    /// </summary>
    public static void SetColors(IReadOnlyDictionary<NKConsoleColor, NKColor> queriedColors) {
        if (queriedColors == null)
            return;

        foreach (var (colKey, col) in queriedColors)
            SetColor((byte)colKey, col);
    }
}