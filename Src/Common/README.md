# NeoKolors.Common

[![Build & Test](https://img.shields.io/github/actions/workflow/status/KryKomDev/NeoKolors/ci.yml?branch=main&style=for-the-badge&label=Build%20%26%20Test&labelColor=%232a313c)](https://github.com/KryKomDev/NeoKolors/actions/workflows/ci.yml) [![NuGet Version](https://img.shields.io/nuget/v/NeoKolors.Common?style=for-the-badge&labelColor=%232a313c&color=%23e051c6)](https://www.nuget.org/packages/NeoKolors.Common) [![NuGet Downloads](https://img.shields.io/nuget/dt/NeoKolors.Common?style=for-the-badge&labelColor=%232a313c&color=%23d69a00)](https://www.nuget.org/packages/NeoKolors.Common) [![License](https://img.shields.io/github/license/KryKomDev/NeoKolors?style=for-the-badge&labelColor=%232a313c&color=%2358a6ff)](https://github.com/KryKomDev/NeoKolors/blob/main/LICENSE)

`NeoKolors.Common` is the foundation library for the NeoKolors ecosystem. It provides optimized
primitives, structures, and utilities for working with console colors, styles, ANSI sequences, and
advanced graphic rendering formats like Sixel.

---

## Key Features

- **Robust Color Models**:
    - [NKColor](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKColor.cs): A
      unified structure representing 24-bit TrueColor (RGB), custom alpha transparency, standard 16
      console colors, 256 xterm console colors, or color inheritance.
    - [NKConsoleColor](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKConsoleColor.cs):
      Extends standard console colors with support for the 6x6x6 RGB color cube and 24 grayscale
      levels.
    - [NKPalette](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKPalette.cs):
      Custom terminal palette managers.
- **Memory-Optimized Styling**:
    - [NKStyle](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKStyle.cs):
      Compresses foreground and
      background [NKColor](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKColor.cs)
      states, [NKTextStyles](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKTextStyles.cs)
      flags,
      and [NKUnderlineStyle](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKUnderlineStyle.cs)
      into a 128-bit explicit layout struct (`Raw0`/`Raw1`), allowing lightweight and hyper-fast
      style
      mutations.
    - [NKTextStyles](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKTextStyles.cs):
      Flag enum supporting Bold, Italic, Underline (with
      multiple [NKUnderlineType](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKUnderlineType.cs)
      modes via `NKUnderlineStyle`), Faint, Blink, Negative, Invisible, and Strikethrough.
- **AnsiString & AnsiStringBuilder**:
    - [AnsiString](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/AnsiString.cs):
      An immutable text structure storing boundary-based `StyleMarker`s and parsing `{:...}` markup
      so layout operations never split escape codes.
    - [AnsiStringBuilder](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/AnsiStringBuilder.cs):
      A mutable builder for composing styled `AnsiString` instances incrementally.
- **Terminal Graphics & Utilities**:
    - [SixelConverter](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/SixelConverter.cs):
      Encodes images into Sixel format byte streams, allowing graphical visual rendering directly
      inside compliant terminal windows.
    - [EscapeCodes](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/EscapeCodes.cs):
      Core database of ANSI sequences for cursor movement, clearing options, styling modifiers, and
      terminal properties.

---

## Core Types

### 1. NKColor

Encapsulates true color, index color, default console colors, and inheritance values:

```csharp
using NeoKolors.Common;

// 24-bit TrueColor RGB
var rgbColor = NKColor.FromRgb(255, 128, 0);

// Predefined 256 xterm index (implicit conversion from NKConsoleColor)
NKColor indexedColor = NKConsoleColor.MAGENTA;

// Transparent / inherit parent style
var inheritColor = NKColor.Inherit;
```

### 2. NKStyle

Bundles formatting into a compact 128-bit struct:

```csharp
using NeoKolors.Common;

var style = new NKStyle(
    textColor: NKColor.FromRgb(255, 255, 255),
    backgroundColor: NKColor.FromRgb(0, 0, 0),
    styles: NKTextStyles.BOLD | NKTextStyles.UNDERLINE
);
```

### 3. AnsiString

Parses `{:...}` style markers and measures visible length cleanly:

```csharp
using NeoKolors.Common;

if (AnsiString.TryParse("{:f#red}Red Text{:f#default}", out var ansiStr))
{
    // Returns 8 (ignores style markers)
    int length = ansiStr.Length;
}
```