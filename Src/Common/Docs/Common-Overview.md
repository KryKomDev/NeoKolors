# NeoKolors Common Overview

The `NeoKolors.Common` package contains the fundamental types, structures, and utilities that
represent styling, colors, and graphics in the NeoKolors ecosystem. It provides optimized types for
text styling, ANSI escape sequence generation, Sixel image formatting, and color palette management.

---

## 1. Core Types

### 1.1 `NKColor`

**[NKColor](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKColor.cs)**
represents a color in the NeoKolors system. It supports:

* **RGB Colors**: Full 24-bit TrueColor (`NKColor.FromRgb(r, g, b)` or `NKColor.FromRgb(0xFF5500)`).
* **Console Colors**: Mapping to the 256-color palette (`NKConsoleColor`) and standard
  `ConsoleColor`.
* **Default & Inherited Colors**: Terminal default (`NKColor.Default`) or cascading inheritance
  (`NKColor.Inherit`).

### 1.2 `NKStyle` & `NKUnderlineStyle`

**[NKStyle](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKStyle.cs)**
combines foreground color, background color, underline styling, and text decorations into a single
128-bit immutable styling struct.

```csharp
using NeoKolors.Common;

// Create a style: Bold green text on inherit background
var style = new NKStyle(
    textColor: NKColor.FromRgb(0, 255, 0),
    backgroundColor: NKColor.Inherit,
    styles: NKTextStyles.BOLD
);
```

### 1.3 `AnsiString`, `AnsiStringBuilder` & `AnsiChar`

* **[AnsiChar](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/AnsiChar.cs)**:
  An individual character paired with its `NKStyle`.
*
**[AnsiString](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/AnsiString.cs)**:
An immutable, styled string structure. It parses bracketed style markers (e.g.
`{:f#red}Hello{:f#default}`)
and stores them as boundary-based index markers.
*
**[AnsiStringBuilder](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/AnsiStringBuilder.cs)**:
A mutable builder for constructing `AnsiString` instances character-by-character or span-by-span.

---

## 2. Text Styles & String Effects

*
**[NKTextStyles](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKTextStyles.cs)**:
Enum flags for ANSI styles (`BOLD`, `FAINT`, `ITALIC`, `UNDERLINE`, `BLINK`, `NEGATIVE`,
`INVISIBLE`, `STRIKETHROUGH`).
*
**[StringEffects](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/StringEffects.cs)**:
Extension methods to wrap strings in raw ANSI escape codes for quick stdout writing:

```csharp
using NeoKolors.Common;

string boldRedText = "Warning"
    .AddStyle(NKTextStyles.BOLD)
    .AddColor(NKColor.Red);
```

---

## 3. Palettes & Color Conversion

*
**[NKPalette](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKPalette.cs)** &
**[NKPalettes](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKPalettes.cs)**:
Structured theme palettes with semantic roles (`Base`, `Background`, `Text`, `TextSecondary`,
`Accent`) and 16 built-in themes.
*
**[PaletteGenerator](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/PaletteGenerator.cs)**:
Procedural palette generation (`MONOCHROMATIC`, `ANALOGOUS`, `COMPLEMENTARY`, `SPLIT_COMPLEMENTARY`,
`SINUSOIDAL`, etc.).
*
**[ColorFormat](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/ColorFormat.cs)**:
Conversions between `NKColor`, `System.Drawing.Color`, `SkiaSharp.SKColor`, HSV, and `ConsoleColor`.

---

## 4. Sixel Graphics (`SixelConverter`)

**[SixelConverter](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/SixelConverter.cs)**
provides high-performance conversion of raster images (via pixel byte arrays) to Sixel byte streams,
enabling hardware-accelerated image drawing on supported terminals.
