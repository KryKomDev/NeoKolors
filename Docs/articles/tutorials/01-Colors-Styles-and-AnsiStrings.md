# Tutorial: Colors, Styles & AnsiStrings (`NeoKolors.Common`)

In this tutorial, you will learn how to create TrueColor and 256-color palettes with `NKColor`, compose bit-packed terminal styles with `NKStyle` and `NKUnderlineStyle`, parse and build rich styled strings using `AnsiString` and `AnsiStringBuilder`, generate color themes with `PaletteGenerator`, and render raster images via `SixelConverter`.

---

## 1. Prerequisites

```bash
dotnet new console -n CommonTutorial
cd CommonTutorial
dotnet add package NeoKolors.Common
```

Ensure UTF-8 output in `Program.cs`:

```csharp
using System.Text;
using NeoKolors.Common;

Console.OutputEncoding = Encoding.UTF8;
```

---

## 2. Working with `NKColor`

`NKColor` is a compact 32-bit `readonly record struct` supporting 24-bit RGB TrueColor, the 256-color `NKConsoleColor` palette, terminal `Default`, and `Inherit` (transparent/cascading) states.

```csharp
// 1. 24-bit TrueColor RGB and Hex
var coral = NKColor.FromRgb(255, 110, 90);
var teal  = NKColor.FromRgb(0x00D4B4);

// 2. Named presets and 256-color palette (NKConsoleColor)
NKColor cyan      = NKColor.Cyan;
NKColor palette   = NKConsoleColor.ORANGE_RED_1; // implicit conversion
NKColor system    = ConsoleColor.DarkMagenta;    // implicit conversion

// 3. Parsing strings (hex, console color names, rgb)
var parsed = NKColor.Parse("#5400FF");

// 4. Special states
var def     = NKColor.Default; // terminal default
var inherit = NKColor.Inherit; // inherit parent style

// 5. Color interpolation (great for gradients & animations)
NKColor mid = NKColor.Lerp(coral, teal, 0.5f);
NKColor inv = coral.GetInverse();

// 6. Direct ANSI escape sequence properties
Console.WriteLine($"{coral.Text}Coral foreground{EscapeCodes.TEXT_COLOR_RESET}");
Console.WriteLine($"{teal.Bckg}{NKColor.Black.Text} Teal badge {EscapeCodes.RESET}");
```

---

## 3. Composing `NKStyle` and `NKUnderlineStyle`

`NKStyle` packs foreground color, background color, text decorations (`NKTextStyles`), and underline styling (`NKUnderlineStyle`) into a 128-bit `readonly record struct`.

```csharp
// Basic style with foreground, background, and text flags
var headingStyle = new NKStyle(
    textColor: NKColor.FromRgb(255, 215, 0),
    backgroundColor: NKColor.FromRgb(28, 30, 42),
    styles: NKTextStyles.BOLD | NKTextStyles.UNDERLINE
);

// Custom colored curly underline (supported in modern terminals like Kitty, WezTerm, Windows Terminal)
var warningStyle = new NKStyle(
    textColor: NKColor.White,
    backgroundColor: NKColor.Inherit,
    styles: NKTextStyles.UNDERLINE,
    underlineStyle: new NKUnderlineStyle(NKColor.Red, NKUnderlineType.CURLY)
);

// Immutable updates using With* helpers
var mutedHeading = headingStyle
    .WithFColor(NKColor.Gray)
    .WithStyles(NKTextStyles.ITALIC);

// Cascading style overlay using << operator (left overrides right unless Inherit)
var parentStyle = new NKStyle(NKColor.White, NKColor.FromRgb(20, 20, 30));
var childStyle  = new NKStyle(NKColor.Cyan, NKColor.Inherit, NKTextStyles.BOLD);
var resolved    = childStyle << parentStyle; // Cyan text on (20,20,30) background, BOLD

Console.WriteLine(resolved.ToAnsi() + "Styled with NKStyle!" + EscapeCodes.RESET);
```

### Quick Inline Styling with `StringEffects`

For quick one-off strings, `StringEffects` provides extension methods on `string`:

```csharp
string badge = " PASS "
    .AddStyle(NKTextStyles.BOLD)
    .AddColor(NKColor.Black)
    .AddColorB(NKColor.Green);

Console.WriteLine(badge);
```

---

## 4. Markup Parsing with `AnsiString`

Unlike raw ANSI escape strings, `AnsiString` stores plain text separately from boundary `StyleMarker`s. That means `.Length`, `.Substring(...)`, `.PadRight(...)`, and `.Chop(...)` always operate on **visible characters**, never splitting escape codes in half.

`AnsiString.Parse` / `TryParse` supports inline `{:...}` style markers:

| Marker | Meaning |
| :--- | :--- |
| `{:b}` `{:i}` `{:u}` `{:f}` `{:l}` `{:n}` `{:v}` `{:s}` | Bold, Italic, Underline, Faint, Blink, Negative, Invisible, Strikethrough (combinable, e.g. `{:bu}`) |
| `{:!b}` `{:!bu}` | Negate specific text style flags |
| `{:f#ff5500}` / `{:f#cyan}` / `{:f#default}` | Set foreground color (6-digit hex, `NKConsoleColor` name with `-` or `_`, `default`, `inherit`) |
| `{:b#1e1e2e}` / `{:b#default}` | Set background color |
| `{{` and `}}` | Literal `{` and `}` braces |

```csharp
var rich = AnsiString.Parse(
    "{:b}{:f#00dcb4}[INFO]{:!b}{:f#default} Loaded {:u}42{:!u} plugins {{ok}}."
);

Console.WriteLine($"Visible length: {rich.Length}"); // "Visible length: 29"
Console.WriteLine($"Plain text:     {rich.Plain}");
Console.WriteLine(rich.ToString());                  // Emits optimized ANSI sequences
```

---

## 5. Building Dynamic Styled Text with `AnsiStringBuilder`

When constructing multi-segment lines or tables programmatically, use `AnsiStringBuilder`:

```csharp
var sb = new AnsiStringBuilder();

sb.CurrentStyle = new NKStyle(NKColor.Cyan, NKColor.Inherit, NKTextStyles.BOLD);
sb.Append("Build Summary: ");

sb.Append("0 errors", new NKStyle(NKColor.Green));
sb.Append(", ");
sb.Append("2 warnings", new NKStyle(NKColor.Yellow, NKColor.Inherit, NKTextStyles.BOLD));
sb.AppendLine();

AnsiString summary = sb.ToAnsiString();
Console.Write(summary.ToString());
```

---

## 6. Color Palettes & Procedural Themes

`NKPalettes` provides 16 built-in themes (such as `NKPalettes.VibrantRainbow`, `NKPalettes.GrayRed`, `NKPalettes.MonoBlue`, `NKPalettes.BlueOrange`), and `PaletteGenerator` creates harmonious schemes from any base color:

```csharp
// Print all built-in palettes to the terminal
NKPalettes.PrintAll();

// Generate a 6-color split-complementary palette
var generated = PaletteGenerator.Generate(new PaletteGenerator.PaletteGeneratorOptions(
    type: PaletteGenerator.PaletteType.SPLIT_COMPLEMENTARY,
    count: 6,
    seed: 1337,
    baseColor: NKColor.FromRgb(84, 0, 255)
));

generated.PrintPalette();

// Access semantic theme roles
NKColor primaryBg = generated.Base;
NKColor panelBg   = generated.Background;
NKColor text      = generated.Text;
NKColor muted     = generated.TextSecondary;
NKColor accent    = generated.Accent;
```

---

## 7. Rendering Raster Images with `SixelConverter`

On Sixel-capable terminals (WezTerm, XTerm, Foot, Kitty/iTerm2/Windows Terminal depending on version), you can convert any `SkiaSharp.SKBitmap` directly into a Sixel byte stream:

```csharp
using SkiaSharp;

using var bitmap = new SKBitmap(120, 60);
using (var canvas = new SKCanvas(bitmap)) {
    canvas.Clear(new SKColor(20, 24, 36));
    using var paint = new SKPaint { Color = new SKColor(0, 220, 180), IsAntialias = true };
    canvas.DrawCircle(60, 30, 24, paint);
}

string sixel = bitmap.ToSixel(alphaThreshold: 128);
Console.Write(sixel);
```

---

## Next Steps

- [NKColor Deep Dive](../../../Src/Common/Docs/NKColor.md)
- [NKStyle & NKUnderlineStyle](../../../Src/Common/Docs/NKStyle.md)
- [AnsiString & AnsiStringBuilder](../../../Src/Common/Docs/Eng/Ansi-String.md)
- [Color Palettes & Generator](../../../Src/Common/Docs/NKPalette.md)
- [Tutorial 2: Console Input, Logging & Exceptions](02-Console-Input-Logging-and-Exceptions.md)
