// NeoKolors
// Copyright (c) 2026 KryKom

using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Extensions;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;
using NeoKolors.Tui.Fonts;

namespace NeoKolors.Tools.NKFont;

public static class PreviewView {
    private static readonly NKStyle SELECTED_STYLE =
        new(NKColor.White, NKColor.DarkGray, NKTextStyles.BOLD);

    private static readonly NKStyle HOVER_STYLE =
        new(NKColor.White, NKColor.FromRgb(45, 45, 50));

    private static readonly NKStyle FOCUS_STYLE =
        new(NKColor.Black, NKColor.Gray, NKTextStyles.BOLD);

    public static IElement Build(EditorState state) {
        // 1. Text input bar (built-in TextInput + presets)
        var textLabel = new MouseRegion(
            new Text(
                new AnsiString(
                    state.PreviewTextInput.HasFocus ? "> Text:" : "┊ Text:",
                    new NKStyle(state.PreviewTextInput.HasFocus ? NKColor.White : NKColor.Gray)
                )
            ),
            _ => state.SetFocus(state.PreviewTextInput)
        );

        void ApplyPreset(string val) {
            state.PreviewText = val;
            state.PreviewTextInput.SetText(val);
        }

        var preset1 = Button.FromText("[Fox]",       _ => ApplyPreset("The quick brown fox jumps over the lazy dog"), new NKStyle(NKColor.Gray), HOVER_STYLE, focusStyle: FOCUS_STYLE, borderStyle: NKBorderStyle.Borderless);
        var preset2 = Button.FromText("[NeoKolors]", _ => ApplyPreset("NeoKolors TUI 2026"),                          new NKStyle(NKColor.Gray), HOVER_STYLE, focusStyle: FOCUS_STYLE, borderStyle: NKBorderStyle.Borderless);
        var preset3 = Button.FromText("[Digits]",    _ => ApplyPreset("0123456789 +-/*=<>"),                          new NKStyle(NKColor.Gray), HOVER_STYLE, focusStyle: FOCUS_STYLE, borderStyle: NKBorderStyle.Borderless);
        var preset4 = Button.FromText("[Upper]",     _ => ApplyPreset("ABCDEFGHIJKLMNOPQRSTUVWXYZ"),                  new NKStyle(NKColor.Gray), HOVER_STYLE, focusStyle: FOCUS_STYLE, borderStyle: NKBorderStyle.Borderless);

        var textBar = new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            alignItems: FlexAlign.CENTER,
            children: new IElement[] {
                textLabel,
                Flex.Item(state.PreviewTextInput, 1, Dimension.Chars(0)),
                preset1, preset2, preset3, preset4
            }
        );

        // 2. Styling Dropdowns (Mode, Colors / Dynamic Gradient Stops, Align)
        var modeDropdown = new Dropdown(
            state.PreviewModeButton,
            BuildDropdownMenuBox(state.PreviewModeList),
            state.PreviewModeDropdownOpen
        );

        var colorsMenu = BuildColorsDropdownMenu(state);
        state.PreviewColorsDropdownMenu = colorsMenu;

        var colorsDropdown = new Dropdown(
            state.PreviewColorsButton,
            colorsMenu,
            state.PreviewColorsDropdownOpen
        );

        var alignDropdown = new Dropdown(
            state.PreviewAlignButton,
            BuildDropdownMenuBox(state.PreviewAlignList),
            state.PreviewAlignDropdownOpen
        );

        var modeLabel = new MouseRegion(
            new Text(new AnsiString(state.PreviewModeButton.HasFocus ? "> Mode:" : "┊ Mode:", new NKStyle(state.PreviewModeButton.HasFocus ? NKColor.White : NKColor.Gray))),
            _ => state.SetFocus(state.PreviewModeButton)
        );

        var colorsLabel = new MouseRegion(
            new Text(new AnsiString(state.PreviewColorsButton.HasFocus ? "> Colors:" : "┊ Colors:", new NKStyle(state.PreviewColorsButton.HasFocus ? NKColor.White : NKColor.Gray))),
            _ => state.SetFocus(state.PreviewColorsButton)
        );

        var alignLabel = new MouseRegion(
            new Text(new AnsiString(state.PreviewAlignButton.HasFocus ? "> Align:" : "┊ Align:", new NKStyle(state.PreviewAlignButton.HasFocus ? NKColor.White : NKColor.Gray))),
            _ => state.SetFocus(state.PreviewAlignButton)
        );
        
        var ansiLabel = new MouseRegion(
            new Text(new AnsiString(state.PreviewAlignButton.HasFocus ? "> Ansi:" : "┊ Ansi:", new NKStyle(state.PreviewAlignButton.HasFocus ? NKColor.White : NKColor.Gray))),
            _ => state.SetFocus(state.PreviewAlignButton)
        );

        var styleRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 2,
            alignItems: FlexAlign.CENTER,
            children: new IElement[] {
                new Flex(direction: FlexDirection.ROW, gap: 1, alignItems: FlexAlign.CENTER, children: new IElement[] { modeLabel, modeDropdown }),
                new Flex(direction: FlexDirection.ROW, gap: 1, alignItems: FlexAlign.CENTER, children: new IElement[] { colorsLabel, colorsDropdown }),
                new Flex(direction: FlexDirection.ROW, gap: 1, alignItems: FlexAlign.CENTER, children: new IElement[] { alignLabel, alignDropdown }),
                new Flex(direction: FlexDirection.ROW, gap: 1, alignItems: FlexAlign.CENTER, children: new IElement[] { ansiLabel, state.PreviewAnsiButton })
            }
        );

        var controlCard = new Border(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                alignItems: FlexAlign.STRETCH,
                children: new IElement[] { textBar, styleRow }
            ),
            style: NKBorderStyle.GetNormal(),
            padding: new Spacing(0, 1)
        );

        // 3. Live Font Rendering
        IElement previewArea;
        var      statsMessage = string.Empty;

        var runtimeFont = state.Project.BuildRuntimeFont();
        var rawInput    = state.PreviewTextInput.Text.AsT ?? state.PreviewText;

        if (runtimeFont != null && !string.IsNullOrEmpty(rawInput)) {
            var rawText  = rawInput.Unescape();
            var text = state.PreviewAnsi ? AnsiString.Parse(rawText) : new AnsiString(rawText);
            var coloring = BuildColoringStrategy(state);

            var renderOpts = new TextRenderingOptions(
                state.PreviewAlign,
                VerticalAlign.TOP,
                false,
                false,
                WordWrapType.WORD,
                coloring
            );

            var availWidth   = Math.Max(30, NKConsole.WindowSize.X - 8);
            var measuredSize = runtimeFont.GetSize(text, renderOpts, availWidth);

            // Find missing symbols
            var missingChars = new HashSet<char>();

            foreach (var ch in text.Plain) {
                if (ch is ' ' or '\t' or '\n' or '\r')
                    continue;

                if (!runtimeFont.Glyphs.Keys.Any(k => k.IsSimple && k.SimpleSymbol == ch))
                    missingChars.Add(ch);
            }

            var missingStr = missingChars.Count > 0
                ? $" | Missing glyphs: {string.Join(" ", missingChars.Select(c => $"'{c}'"))}"
                : " | All symbols mapped!";

            statsMessage = $"Measured: {measuredSize.X} x {measuredSize.Y} chars | Total font glyphs: {runtimeFont.Glyphs.Count}{missingStr}";

            var previewScroll = new ScrollViewer(
                new PreviewCanvasElement(runtimeFont, text, renderOpts),
                ScrollBarVisibility.AUTO,
                ScrollBarVisibility.DISABLED,
                theme: new ScrollBarTheme {
                    TrackStyle = new NKStyle(NKColor.DarkGray),
                    ThumbStyle = new NKStyle(NKColor.Gray)
                }
            );

            previewArea = previewScroll;
        }
        else if (runtimeFont == null) {
            previewArea = new Text(
                new AnsiString(
                    " Could not build runtime font for preview.\nEnsure at least one glyph is defined.",
                    new NKStyle(NKColor.Gray)
                )
            );
        }
        else {
            statsMessage = $"Total font glyphs: {runtimeFont.Glyphs.Count} | Enter text above to preview";

            previewArea = new Text(
                new AnsiString(
                    " (enter preview text above)",
                    new NKStyle(NKColor.DarkGray)
                )
            );
        }

        var statsText = new Text(
            new AnsiString(statsMessage, new NKStyle(NKColor.DarkGray))
        );

        return new Flex(
            direction: FlexDirection.COLUMN,
            gap: 0,
            alignItems: FlexAlign.STRETCH,
            children: new IElement[] {
                controlCard,
                Flex.Item(
                    new Border(
                        new Flex(
                            direction: FlexDirection.COLUMN,
                            children: new IElement[] {
                                Flex.Item(previewArea, 1, Dimension.Chars(0)),
                                statsText
                            }
                        ),
                        style: NKBorderStyle.GetNormal(),
                        padding: new Spacing(0, 1)
                    ),
                    1
                )
            }
        );
    }

    private static IColoringStrategy BuildColoringStrategy(EditorState state) {
        if (state.PreviewColorMode == PreviewColorMode.SOLID)
            return ColoringStrategies.Solid(state.PreviewColor);

        state.EnsureGradientStopsValid();

        var rgbCount = 0;

        for (var i = 0; i < state.PreviewGradientStops.Count; i++)
            if (state.PreviewGradientStops[i].IsRgb)
                rgbCount++;

        NKColor[] stops;

        if (rgbCount >= 2) {
            stops = new NKColor[rgbCount];
            var idx = 0;

            for (var i = 0; i < state.PreviewGradientStops.Count; i++)
                if (state.PreviewGradientStops[i].IsRgb)
                    stops[idx++] = state.PreviewGradientStops[i];
        }
        else {
            stops = [NKColor.FromRgb(0, 255, 255), NKColor.FromRgb(255, 0, 255)];
        }

        return state.PreviewColorMode == PreviewColorMode.HGRAD
            ? ColoringStrategies.HGrad(stops)
            : ColoringStrategies.VGrad(stops);
    }

    private static IElement BuildColorsDropdownMenu(EditorState state) {
        if (state.PreviewColorMode == PreviewColorMode.SOLID) {
            var rgbRow = new Flex(
                direction: FlexDirection.ROW,
                gap: 1,
                alignItems: FlexAlign.CENTER,
                children: new IElement[] {
                    new Text(new AnsiString("RGB:", new NKStyle(NKColor.Gray, NKColor.Black))),
                    Flex.Item(state.PreviewRgbColorInput, 1, Dimension.Chars(16)),
                    new Text(new AnsiString("■", new NKStyle(state.PreviewColor, NKColor.Black)))
                }
            );

            var children = new List<IElement> {
                new Text(new AnsiString("Preset Colors", new NKStyle(NKColor.White, NKColor.Black, NKTextStyles.BOLD))),
                state.PreviewColorPresetList,
                new HorizontalDivider(new NKStyle(NKColor.DarkGray)),
                rgbRow
            };

            if (!string.IsNullOrEmpty(state.PreviewRgbError))
                children.Add(new Text(new AnsiString(state.PreviewRgbError, new NKStyle(NKColor.Red, NKColor.Black))));

            return BuildDropdownMenuBox(
                new Flex(
                    direction: FlexDirection.COLUMN,
                    gap: 0,
                    alignItems: FlexAlign.STRETCH,
                    children: children.ToArray()
                )
            );
        }

        // Dynamic ordered gradient stops UI
        state.EnsureGradientStopsValid();
        var stopRows = new List<IElement>();
        var stops    = state.PreviewGradientStops;
        var active   = Math.Clamp(state.PreviewActiveStopIndex, 0, Math.Max(0, stops.Count - 1));

        for (var i = 0; i < stops.Count; i++) {
            var idx        = i;
            var stopColor  = stops[i];
            var isSelected = i == active;

            var prefix    = $"{(isSelected ? ">" : " ")} #{idx + 1} ";
            var swatchPos = prefix.Length;

            var stopLabel = new AnsiString(
                $"{prefix}■ {EditorState.FormatColorName(stopColor)}",
                new AnsiString.StyleMarker(
                    0,
                    new NKStyle(
                        isSelected ? NKColor.White : NKColor.Gray,
                        NKColor.Inherit
                    )
                ),
                new AnsiString.StyleMarker(
                    swatchPos,
                    new NKStyle(stopColor, NKColor.Inherit)
                ),
                new AnsiString.StyleMarker(
                    swatchPos + 1,
                    new NKStyle(
                        isSelected ? NKColor.White : NKColor.Gray,
                        NKColor.Inherit,
                        isSelected ? NKTextStyles.BOLD : NKTextStyles.NONE
                    )
                )
            );

            var selectBtn = Button.FromText(
                stopLabel,
                _ => state.SelectGradientStop(idx),
                new NKStyle(isSelected ? NKColor.White : NKColor.Gray, NKColor.Black),
                HOVER_STYLE,
                focusStyle: FOCUS_STYLE,
                borderStyle: NKBorderStyle.Borderless
            );

            var upBtn = Button.FromText(
                "[↑]",
                _ => state.MoveGradientStop(idx, -1),
                new NKStyle(idx > 0 ? NKColor.Gray : NKColor.DarkGray, NKColor.Black),
                HOVER_STYLE,
                focusStyle: FOCUS_STYLE,
                borderStyle: NKBorderStyle.Borderless
            );

            var downBtn = Button.FromText(
                "[↓]",
                _ => state.MoveGradientStop(idx, 1),
                new NKStyle(idx < stops.Count - 1 ? NKColor.Gray : NKColor.DarkGray, NKColor.Black),
                HOVER_STYLE,
                focusStyle: FOCUS_STYLE,
                borderStyle: NKBorderStyle.Borderless
            );

            var rowChildren = new List<IElement> {
                Flex.Item(selectBtn, 1),
                upBtn,
                downBtn
            };

            if (stops.Count > 2)
                rowChildren.Add(
                    Button.FromText(
                        "[✕]",
                        _ => state.RemoveGradientStop(idx),
                        new NKStyle(NKColor.Gray,  NKColor.Black),
                        new NKStyle(NKColor.White, NKColor.DarkRed, NKTextStyles.BOLD),
                        focusStyle: FOCUS_STYLE,
                        borderStyle: NKBorderStyle.Borderless
                    )
                );

            stopRows.Add(
                new Flex(
                    direction: FlexDirection.ROW,
                    gap: 1,
                    alignItems: FlexAlign.CENTER,
                    children: rowChildren.ToArray()
                )
            );
        }

        var addStopBtn = Button.FromText(
            "[+ Add Stop]",
            _ => state.AddGradientStop(),
            new NKStyle(NKColor.White, NKColor.Black, NKTextStyles.BOLD),
            HOVER_STYLE,
            focusStyle: FOCUS_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var doneBtn = Button.FromText(
            "[Done]",
            _ => {
                state.PreviewColorsDropdownOpen.Value = false;
                state.SetFocus(state.PreviewColorsButton);
            },
            new NKStyle(NKColor.Gray, NKColor.Black),
            HOVER_STYLE,
            focusStyle: FOCUS_STYLE,
            borderStyle: NKBorderStyle.Borderless
        );

        var headerBar = new Flex(
            direction: FlexDirection.ROW,
            gap: 2,
            justifyContent: JustifyContent.SPACE_BETWEEN,
            alignItems: FlexAlign.CENTER,
            children: new IElement[] {
                new Text(new AnsiString("Gradient Stops", new NKStyle(NKColor.White, NKColor.Black, NKTextStyles.BOLD))),
                new Flex(direction: FlexDirection.ROW, gap: 1, children: new IElement[] { addStopBtn, doneBtn })
            }
        );

        var activeColor = stops.Count > 0 ? stops[active] : state.PreviewColor;

        var editStopRgbRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            alignItems: FlexAlign.CENTER,
            children: new IElement[] {
                new Text(new AnsiString($"#{active + 1} RGB:", new NKStyle(NKColor.Gray, NKColor.Black))),
                Flex.Item(state.PreviewRgbColorInput, 1, Dimension.Chars(16)),
                new Text(new AnsiString("■", new NKStyle(activeColor, NKColor.Black)))
            }
        );

        var menuItems = new List<IElement> {
            headerBar,
            new Flex(direction: FlexDirection.COLUMN, gap: 0, alignItems: FlexAlign.STRETCH, children: stopRows.ToArray()),
            new HorizontalDivider(new NKStyle(NKColor.DarkGray)),
            editStopRgbRow
        };

        if (!string.IsNullOrEmpty(state.PreviewRgbError))
            menuItems.Add(new Text(new AnsiString(state.PreviewRgbError, new NKStyle(NKColor.Red, NKColor.Black))));

        return BuildDropdownMenuBox(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 0,
                alignItems: FlexAlign.STRETCH,
                children: menuItems.ToArray()
            )
        );
    }

    private static IElement BuildDropdownMenuBox(IElement menuContent) =>
        new Border(
            menuContent,
            style: NKBorderStyle.GetNormal(new NKStyle(NKColor.Gray, NKColor.Black)),
            background: NKColor.Black,
            padding: new Spacing(0, 1)
        );

    private sealed class PreviewCanvasElement(
        IAsciiFont           font,
        AnsiString           text,
        TextRenderingOptions options
    ) : IElement {
        public Size2D Measure(LayoutContext context) {
            var maxWidth = context.Parent.X is > 0 and < int.MaxValue / 4 ? context.Parent.X : 80;
            var measured = font.GetSize(text, options, maxWidth);

            return new Size2D(Math.Max(1, measured.X), Math.Max(1, measured.Y));
        }

        public void Render(RenderContext context, Size2D parent) {
            if (parent.X <= 0 || parent.Y <= 0)
                return;

            var measured = font.GetSize(text, options, parent.X);
            var canvasW  = Math.Max(1, Math.Max(parent.X, measured.X));
            var canvasH  = Math.Max(1, measured.Y);

            using var offscreen = new NKCharCanvas(canvasW, canvasH);
            var       bounds    = new Rect2D(0, 0, canvasW, canvasH);
            font.DrawString(text, offscreen, bounds, options);

            for (var y = 0; y < canvasH; y++)
            for (var x = 0; x < canvasW; x++) {
                var cell = offscreen.Data[x, y];

                if (cell.Flags.GetIsTransparent())
                    continue;

                if (cell.Char == ' ' && cell.Style == NKStyle.Default)
                    continue;

                context.Draw(new AnsiChar(cell.Char, cell.Style), x, y, 0);
            }
        }
    }
}