// NeoKolors
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tools.NKFont;

/// <summary>
///     Interactive TUI editor entry point for inspecting and editing nkfont definitions and
///     glyphs.
/// </summary>
public static class NKFontEditor {
    /// <summary>
    ///     Starts the interactive TUI font editor for the given font project path.
    /// </summary>
    /// <param name="path">Path to the font project folder or XML font definition.</param>
    public static void Start(string path) {
        var app = new EditorApp(path);
        app.Run();
    }
}