# Color Palettes and Schemes

**[NKPalette](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKPalette.cs)** is
a readonly utility struct that represents a structured collection of at least 5 colors. It acts as
the core theme provider for TUI components, layouts, and styled console output.

---

## 1. Structure of a Theme Palette

An `NKPalette` contains a minimum of 5 mapped colors. By convention, these are structured at
specific indices to define a UI theme layout:

| Index | Property        | Description                                                                 |
|-------|-----------------|-----------------------------------------------------------------------------|
| **0** | `Base`          | The primary brand or key UI background color.                               |
| **1** | `Background`    | The secondary panel, border, or card background color.                      |
| **2** | `Text`          | The main high-contrast text color (e.g. white or light gray).               |
| **3** | `TextSecondary` | The secondary text color for captions or descriptions.                      |
| **4** | `Accent`        | The highlighting color for hovered/focused buttons, selections, or accents. |

---

## 2. Instantiating a Palette

`NKPalette` offers multiple constructors depending on your color source:

### 2.1 From an Array of Colors

Initialize a palette directly using an array of `NKColor` or `System.Drawing.Color` objects:

```csharp
var myColors = new NKColor[] {
    NKColor.FromRgb(30, 30, 30),   // Base
    NKColor.FromRgb(45, 45, 45),   // Background
    NKColor.FromRgb(240, 240, 240), // Text
    NKColor.FromRgb(180, 180, 180), // TextSecondary
    NKColor.FromRgb(0, 180, 255)    // Accent
};

var palette = new NKPalette(myColors);
```

### 2.2 From URL-Encoded Hyphen Strings

You can load themes directly from a hyphenated hex string (useful when importing palettes from
online generation sites):

```csharp
// Format: "rrggbb-rrggbb-rrggbb-rrggbb-rrggbb"
var urlPalette = new NKPalette("1e1e1e-2d2d2d-f0f0f0-b4b4b4-00b4ff");
```

---

## 3. Procedural Palette Generation (`PaletteGenerator` & `NKPalette`)

To construct visually pleasing color schemes automatically, use
**[PaletteGenerator](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/PaletteGenerator.cs)**
or `NKPalette.GeneratePalette(...)`:

```csharp
using NeoKolors.Common;

// Generate via PaletteGenerator with color harmony rules
var generated = PaletteGenerator.Generate(new PaletteGenerator.PaletteGeneratorOptions(
    type: PaletteGenerator.PaletteType.SPLIT_COMPLEMENTARY,
    count: 6,
    seed: 42,
    baseColor: NKColor.FromRgb(84, 0, 255)
));

// Supported PaletteType values:
// RANDOM, MONOCHROMATIC, SHADES, ANALOGOUS, COMPLEMENTARY,
// SPLIT_COMPLEMENTARY, COMPOUND, TRIANGLE, SQUARE, SINUSOIDAL

// Or use cosine-based procedural generation directly on NKPalette
NKPalette cosinePalette = NKPalette.GeneratePalette(seed: 42, colorCount: 8);
```

---

## 4. Built-in Palettes (`NKPalettes`)

The static class
**[NKPalettes](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKPalettes.cs)**
contains 16 pre-configured palettes:

`VermilionGreen`, `VibrantRainbow`, `Green`, `GreenExtended`, `PinkishHeaven`, `BrownBlue`,
`BlueOrange`, `Purple`, `BlueGray`, `PaleBlue`, `BrownPink`, `Gymlit`, `GrayRed`, `MonoBlue`,
`OldSchool`, and `OldSchoolExtended`.

### Usage Example

```csharp
using NeoKolors.Common;

NKPalette theme = NKPalettes.VibrantRainbow;
Console.WriteLine($"Accent Color: {theme.Accent}");

// Preview all built-in palettes in the terminal
NKPalettes.PrintAll();
```

---

## 5. Resolving Palette Colors (`NKPaletteResolver`)

`NKPaletteResolver` resolves 256-color `NKConsoleColor` indices to RGB components and allows
customizing the active palette mapping at runtime via `SetColor`, `SetColors`, `GetRgb`, and
`ResetToDefaults`.
