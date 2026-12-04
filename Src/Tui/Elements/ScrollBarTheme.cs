// NeoKolors
// Copyright (c) krystof 2026

using NeoKolors.Common;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Visual styling configuration for scrollbar tracks and thumbs.
/// </summary>
public readonly record struct ScrollBarTheme {
    /// <summary>Character used to render vertical track cells.</summary>
    public char VerticalTrackChar { get; init; } = '│';

    /// <summary>Character used to render vertical thumb cells.</summary>
    public char VerticalThumbChar { get; init; } = '█';

    /// <summary>Character used to render horizontal track cells.</summary>
    public char HorizontalTrackChar { get; init; } = '─';

    /// <summary>Character used to render horizontal thumb cells.</summary>
    public char HorizontalThumbChar { get; init; } = '█';

    /// <summary>Style applied to scrollbar track cells.</summary>
    public NKStyle TrackStyle { get; init; } = NKStyle.Default;

    /// <summary>Style applied to scrollbar thumb cells.</summary>
    public NKStyle ThumbStyle { get; init; } = NKStyle.Default;

    public ScrollBarTheme() { }

    /// <summary>Default theme using box-drawing lines and solid blocks.</summary>
    public static ScrollBarTheme Default { get; } = new();

    /// <summary>Shaded theme using light shade for tracks and medium shade for thumbs.</summary>
    public static ScrollBarTheme Shaded { get; } = new() {
        VerticalTrackChar   = '░',
        VerticalThumbChar   = '▓',
        HorizontalTrackChar = '░',
        HorizontalThumbChar = '▓'
    };

    /// <summary>Minimal theme using thin ASCII characters.</summary>
    public static ScrollBarTheme Minimal { get; } = new() {
        VerticalTrackChar   = '|',
        VerticalThumbChar   = '#',
        HorizontalTrackChar = '-',
        HorizontalThumbChar = '#'
    };
}