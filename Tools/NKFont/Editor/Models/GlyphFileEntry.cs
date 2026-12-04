// NeoKolors
// Copyright (c) 2026 KryKom

using Metriks;

namespace NeoKolors.Tools.NKFont;

/// <summary>
///     Represents an editable ASCII glyph file (<c>.nkg</c>) on disk or pending creation in
///     memory.
///     Multiple <see cref="GlyphItem" /> entries in <c>Map.xml</c> may reference the same
///     file.
/// </summary>
public sealed class GlyphFileEntry {
    public string       RelativePath { get; set; } = string.Empty;
    public List<string> Lines        { get; set; } = [" "];
    public bool         IsModified   { get; set; }
    public bool         ExistsOnDisk { get; set; }

    public int    Width  => Lines.Count == 0 ? 0 : Lines.Max(l => l.Length);
    public int    Height => Lines.Count;
    public Size2D Size   => new(Width, Height);

    public char GetCell(int x, int y) => GetCell(Lines, x, y);

    public void SetCell(int x, int y, char c) {
        if (SetCell(Lines, x, y, c))
            IsModified = true;
    }

    public void EnsureCapacity(int width, int height) => EnsureCapacity(Lines, width, height);

    public void Resize(int newWidth, int newHeight) {
        Resize(Lines, newWidth, newHeight);
        IsModified = true;
    }

    public void Clear() {
        Clear(Lines);
        IsModified = true;
    }

    public void Trim() {
        Trim(Lines);
        IsModified = true;
    }

    internal static char GetCell(IReadOnlyList<string> lines, int x, int y) {
        if (y < 0 || y >= lines.Count)
            return ' ';

        var line = lines[y];

        return x < 0 || x >= line.Length ? ' ' : line[x];
    }

    internal static bool SetCell(List<string> lines, int x, int y, char c) {
        if (x < 0 || y < 0)
            return false;

        EnsureCapacity(lines, x + 1, y + 1);

        var line  = lines[y];
        var chars = line.PadRight(x + 1).ToCharArray();
        chars[x] = c;
        lines[y] = new string(chars);

        return true;
    }

    internal static void EnsureCapacity(List<string> lines, int width, int height) {
        width  = Math.Max(1, width);
        height = Math.Max(1, height);

        while (lines.Count < height)
            lines.Add(new string(' ', width));

        for (var i = 0; i < lines.Count; i++)
            if (lines[i].Length < width)
                lines[i] = lines[i].PadRight(width);
    }

    internal static void Resize(List<string> lines, int newWidth, int newHeight) {
        newWidth  = Math.Clamp(newWidth,  1, 60);
        newHeight = Math.Clamp(newHeight, 1, 40);

        while (lines.Count > newHeight)
            lines.RemoveAt(lines.Count - 1);

        while (lines.Count < newHeight)
            lines.Add(new string(' ', newWidth));

        for (var i = 0; i < lines.Count; i++)
            if (lines[i].Length > newWidth)
                lines[i] = lines[i][..newWidth];
            else if (lines[i].Length < newWidth)
                lines[i] = lines[i].PadRight(newWidth);
    }

    internal static void Clear(List<string> lines) {
        var w = lines.Count == 0 ? 1 : Math.Max(1, lines.Max(l => l.Length));
        var h = Math.Max(1, lines.Count);
        lines.Clear();

        for (var i = 0; i < h; i++)
            lines.Add(new string(' ', w));
    }

    internal static void Trim(List<string> lines) {
        if (lines.Count == 0) {
            lines.Add(" ");

            return;
        }

        var minX = int.MaxValue;
        var maxX = -1;
        var minY = int.MaxValue;
        var maxY = -1;

        for (var y = 0; y < lines.Count; y++) {
            var line = lines[y];

            for (var x = 0; x < line.Length; x++)
                if (line[x] != ' ') {
                    minX = Math.Min(minX, x);
                    maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y);
                    maxY = Math.Max(maxY, y);
                }
        }

        if (maxX < 0) {
            lines.Clear();
            lines.Add(" ");

            return;
        }

        var newLines = new List<string>(maxY - minY + 1);

        for (var y = minY; y <= maxY; y++) {
            var line   = lines[y];
            var length = Math.Max(0, Math.Min(line.Length - minX, maxX - minX + 1));
            var slice  = minX < line.Length ? line.Substring(minX, length) : string.Empty;
            newLines.Add(slice.PadRight(maxX - minX + 1));
        }

        lines.Clear();
        lines.AddRange(newLines);
    }
}