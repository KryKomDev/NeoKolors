// NeoKolors
// Copyright (c) 2026 KryKom

using NeoKolors.Common;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Encapsulates the visual styling and glyph configuration for a track-based slider
///     element.
/// </summary>
public record SliderStyle {
    public char    TrackChar         { get; init; } = '─';
    public char    FilledChar        { get; init; } = '━';
    public char    ThumbChar         { get; init; } = '●';
    public NKStyle TrackStyle        { get; init; } = new(NKColor.DarkGray);
    public NKStyle FilledStyle       { get; init; } = new(NKColor.Cyan, styles: NKTextStyles.BOLD);
    public NKStyle ThumbStyle        { get; init; } = new(NKColor.White, styles: NKTextStyles.BOLD);
    public NKStyle FocusedThumbStyle { get; init; } = new(NKColor.Black, NKColor.Cyan, NKTextStyles.BOLD);
    public NKStyle ValueStyle        { get; init; } = new(NKColor.White, styles: NKTextStyles.BOLD);
    public bool    ShowValue         { get; init; } = true;
    public string  ValueFormat       { get; init; } = "{0:G}";

    /// <summary>Default slider with smooth line track and solid dot thumb.</summary>
    public static SliderStyle Default { get; } = new();

    /// <summary>Solid block slider with filled blocks and light shade track.</summary>
    public static SliderStyle Blocks { get; } = new() {
        TrackChar   = '░',
        FilledChar  = '█',
        ThumbChar   = '█',
        TrackStyle  = new NKStyle(NKColor.FromRgb(60, 60, 60)),
        FilledStyle = new NKStyle(NKColor.Cyan),
        ThumbStyle  = new NKStyle(NKColor.White)
    };

    /// <summary>Clean ASCII slider using '-', '=', and '#'.</summary>
    public static SliderStyle Minimal { get; } = new() {
        TrackChar  = '-',
        FilledChar = '=',
        ThumbChar  = '#'
    };

    /// <summary>Dotted slider style.</summary>
    public static SliderStyle Dots { get; } = new() {
        TrackChar  = '·',
        FilledChar = '•',
        ThumbChar  = 'O'
    };
}