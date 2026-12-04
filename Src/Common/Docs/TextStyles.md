# Text Styles (`NKTextStyles`) and String Effects

**[NKTextStyles](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKTextStyles.cs)**
is a bit-flag enum that defines styling effects and text decorations on terminal cells. These map
directly to Standard ECMA-48 Graphic Rendition (SGR) escape codes.

---

## 1. Bit-Flag Definitions

```csharp
[Flags]
[HasFlagPrefix("Is")]
public enum NKTextStyles : byte
{
    NONE          = 0,
    BOLD          = 1 << 0,  // ANSI SGR 1
    FAINT         = 1 << 1,  // ANSI SGR 2
    ITALIC        = 1 << 2,  // ANSI SGR 3
    UNDERLINE     = 1 << 3,  // ANSI SGR 4
    BLINK         = 1 << 4,  // ANSI SGR 5
    NEGATIVE      = 1 << 5,  // ANSI SGR 7
    INVISIBLE     = 1 << 6,  // ANSI SGR 8
    STRIKETHROUGH = 1 << 7,  // ANSI SGR 9
    ALL           = BOLD | FAINT | ITALIC | UNDERLINE | BLINK | NEGATIVE | INVISIBLE | STRIKETHROUGH
}
```

The generated `IsBold`, `IsItalic`, `IsUnderline`, etc. properties/extension helpers on
`NKTextStyles`
let you check flags cleanly, and `GetEscSeq()`, `GetOvrEscSeq()`, and `GetNegEscSeq()` generate SGR
sequences directly.

---

## 2. Applying Styles to Strings with `StringEffects`

The
**[StringEffects](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/StringEffects.cs)**
class provides extension methods on `string` to wrap text in raw ANSI escape codes:

```csharp
using NeoKolors.Common;

string warningText = "CRITICAL WARNING"
    .AddStyle(NKTextStyles.BOLD | NKTextStyles.ITALIC)
    .AddColor(NKColor.Red);

Console.WriteLine(warningText);
```

### Supported `StringEffects` Helpers

- `AddColor(...)` / `AddColorB(...)`: Foreground / background colors via hex, RGB bytes, `NKColor`,
  `NKConsoleColor`, or `ConsoleColor`.
- `AddColors(NKColor fg, NKColor bg)` / `ApplyColors(...)`: Apply foreground and background
  together.
- `AddStyle(NKTextStyles)` / `ApplyStyle(NKStyle)` / `AddCStyle(NKTextStyles)`: Wrap text with SGR
  style flags or full `NKStyle`.
