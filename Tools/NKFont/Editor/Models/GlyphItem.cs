// NeoKolors
// Copyright (c) 2026 KryKom

using Metriks;
using NeoKolors.Common;

namespace NeoKolors.Tools.NKFont;

/// <summary>
///     XML V3 <c>Map.xml</c> glyph definition element type.
/// </summary>
public enum GlyphDefinitionType {
    COMPONENT,
    LIGATURE,
    COMPOUND,
    AUTO_COMPOUND,
    UNDERLINE,
    STRIKETHROUGH
}

/// <summary>
///     Represents an editable in-memory <c>Map.xml</c> glyph definition and its linked ASCII
///     art lines.
/// </summary>
public sealed class GlyphItem {
    public GlyphDefinitionType Type { get; set; } = GlyphDefinitionType.COMPONENT;

    public string  Symbol { get; set; } = string.Empty;
    public string? Id     { get; set; }

    public bool IsLigature {
        get => Type == GlyphDefinitionType.LIGATURE;
        set {
            if (value)
                Type = GlyphDefinitionType.LIGATURE;
            else if (Type == GlyphDefinitionType.LIGATURE)
                Type = GlyphDefinitionType.COMPONENT;
        }
    }

    public string       FilePath          { get; set; } = string.Empty;
    public int          Baseline          { get; set; }
    public NKTextStyles Styles            { get; set; } = NKTextStyles.NONE;
    public string?      AlignPoints       { get; set; }
    public string?      AlignPointMarkers { get; set; }
    public string?      AlignPointReplace { get; set; }
    public string?      Mask              { get; set; }

    // Compound fields
    public string  Main      { get; set; } = string.Empty;
    public string  Secondary { get; set; } = string.Empty;
    public string? Align     { get; set; }

    // AutoCompound fields
    public string  Base               { get; set; } = string.Empty;
    public bool    IsBaseMain         { get; set; }
    public bool    SecondaryAfterBase { get; set; }
    public string? ApplicableGroups   { get; set; }
    public string? ApplicableChars    { get; set; }

    // Effect glyph fields (Underline / Strikethrough)
    public bool AboveLetters { get; set; }

    public bool HasFile =>
        Type is GlyphDefinitionType.COMPONENT
            or GlyphDefinitionType.LIGATURE
            or GlyphDefinitionType.UNDERLINE
            or GlyphDefinitionType.STRIKETHROUGH;

    /// <summary>
    ///     The ASCII / character lines that define the glyph art.
    ///     When loaded in a <see cref="FontProject" />, shares the underlying
    ///     <see cref="GlyphFileEntry.Lines" /> list.
    /// </summary>
    public List<string> Lines { get; set; } = [];

    public bool IsModified { get; set; }

    public int Width  => Lines.Count == 0 ? 0 : Lines.Max(l => l.Length);
    public int Height => Lines.Count;

    public Size2D Size => new(Width, Height);

    public char GetCell(int x, int y) => GlyphFileEntry.GetCell(Lines, x, y);

    public void SetCell(int x, int y, char c) {
        if (GlyphFileEntry.SetCell(Lines, x, y, c))
            IsModified = true;
    }

    public void EnsureCapacity(int width, int height) => GlyphFileEntry.EnsureCapacity(Lines, width, height);

    public void Resize(int newWidth, int newHeight) {
        GlyphFileEntry.Resize(Lines, newWidth, newHeight);
        IsModified = true;
    }

    public void Clear() {
        GlyphFileEntry.Clear(Lines);
        IsModified = true;
    }

    public void Trim() {
        GlyphFileEntry.Trim(Lines);
        IsModified = true;
    }

    public GlyphItem Clone() =>
        new() {
            Type               = Type,
            Symbol             = Symbol,
            Id                 = Id,
            FilePath           = FilePath,
            Baseline           = Baseline,
            Styles             = Styles,
            AlignPoints        = AlignPoints,
            AlignPointMarkers  = AlignPointMarkers,
            AlignPointReplace  = AlignPointReplace,
            Mask               = Mask,
            Main               = Main,
            Secondary          = Secondary,
            Align              = Align,
            Base               = Base,
            IsBaseMain         = IsBaseMain,
            SecondaryAfterBase = SecondaryAfterBase,
            ApplicableGroups   = ApplicableGroups,
            ApplicableChars    = ApplicableChars,
            AboveLetters       = AboveLetters,
            Lines              = [.. Lines],
            IsModified         = IsModified
        };
}