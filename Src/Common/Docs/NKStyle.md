# NKStyle & NKUnderlineStyle Deep Dive

**[NKStyle](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKStyle.cs)**
manages text and cell styling in the NeoKolors ecosystem. It packages foreground colors, background
colors, active text decorations, and custom underline styling into a compact 128-bit container.

---

## 1. Internal Bit-Packed Representation

To support high-frequency terminal drawing without heap allocations, `NKStyle` is structured as an
explicit-layout `readonly record struct` spanning two 64-bit unsigned integers (`_raw0` and `_raw1`,
16 bytes total).

```csharp
[ProtoContract(Surrogate = typeof(NKStyleSurrogate))]
[StructLayout(LayoutKind.Explicit, Size = sizeof(ulong) * 2)]
public readonly record struct NKStyle : IFormattable, IParsable<NKStyle>
```

### Explicit Field Layout

- **Bytes 0–3 (`_fColor`)**: Foreground `NKColor` (`FColor`).
- **Bytes 4–7 (`_bColor`)**: Background `NKColor` (`BColor`).
- **Byte 8 (`_styleData`)**: Active `NKTextStyles` bit flags (`Styles`).
- **Byte 9 (`_styleInherit`)**: Inherited style mask (`InheritedStyles`).
- **Bytes 10–13 (`_underlineStyle`)**: 32-bit `NKUnderlineStyle` (underline `NKColor`,
  `NKUnderlineType`, and `InheritType`).

---

## 2. Text Styles Flags (`NKTextStyles`) & `NKUnderlineStyle`

Text styles are represented by the flag enum
**[NKTextStyles](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKTextStyles.cs)**,
which maps directly to ANSI graphic rendition escape codes:

```csharp
[Flags]
[HasFlagPrefix("Is")]
public enum NKTextStyles : byte
{
    NONE          = 0,
    BOLD          = 1 << 0,  // ANSI 1
    FAINT         = 1 << 1,  // ANSI 2
    ITALIC        = 1 << 2,  // ANSI 3
    UNDERLINE     = 1 << 3,  // ANSI 4
    BLINK         = 1 << 4,  // ANSI 5
    NEGATIVE      = 1 << 5,  // ANSI 7
    INVISIBLE     = 1 << 6,  // ANSI 8
    STRIKETHROUGH = 1 << 7,  // ANSI 9
    ALL           = BOLD | FAINT | ITALIC | UNDERLINE | BLINK | NEGATIVE | INVISIBLE | STRIKETHROUGH
}
```

For styled underlines (thick, curly, dotted, dashed, and independent underline color), use
**[NKUnderlineStyle](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/NKUnderlineStyle.cs)**
with `NKUnderlineType` (`NORMAL`, `THICK`, `CURLY`, `DOTTED`, `DASHED`).

---

## 3. Creating & Mutating Styles

`NKStyle` is immutable; create instances via its constructor and derive variants with `With*`
helpers
or the cascading `<<` operator:

```csharp
using NeoKolors.Common;

// 1. Create a custom style: bold red text on a dark gray background
var customStyle = new NKStyle(
    textColor: NKColor.FromRgb(255, 100, 100),
    backgroundColor: NKConsoleColor.GRAY_15,
    styles: NKTextStyles.BOLD,
    underlineStyle: new NKUnderlineStyle(NKColor.Yellow, NKUnderlineType.CURLY)
);

// 2. Derive a new style with italic added
var italicStyle = customStyle.WithStyles(customStyle.Styles | NKTextStyles.ITALIC);

// 3. Cascade a child style over a parent style (child overrides non-inherited fields)
var resolved = childStyle << parentStyle;
```

---

## 4. High-Performance Style Transitions

When rendering strings to the console, writing raw ANSI escape sequences for every single cell is
slow. `NKStyle` computes **minimal difference transition sequences** using `NKStyle.GetEscSeq(...)`:

```csharp
var sb = new StringBuilder();

// Emits only the ANSI codes needed to transition from previousStyle to currentStyle
sb.Append(NKStyle.GetEscSeq(previousStyle, currentStyle));
```

### Transition Optimization Rules

- If both foreground and background colors are identical to the previous cell, no color codes are
  written.
- If text style effects are disabled (e.g., bold was active and is now inactive), reset/negation
  codes are emitted cleanly without redundant SGR sequences.
- If a style is added (e.g., adding italic), only the specific addition code is written (`\e[3m`).

---

## 5. Binary Serialization (Protobuf)

`NKStyle` is configured with `protobuf-net` using an internal surrogate `NKStyleSurrogate`:

```csharp
[ProtoContract(Surrogate = typeof(NKStyleSurrogate))]
[StructLayout(LayoutKind.Explicit, Size = sizeof(ulong) * 2)]
public readonly record struct NKStyle : IFormattable, IParsable<NKStyle>
```

The surrogate serializes the raw 64-bit integer words (`Raw0` and `Raw1`), ensuring high throughput
and allowing `NKStyle` to be used directly in any Protobuf contract (such as [
`AnsiStringSerializer`](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/AnsiStringSerializer.cs)
and `NKFontSerializer`).

For architectural details, update procedures, and best practices, consult
the [Binary Serialization & Class Update Guide](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Common/Docs/Serialization-Guide.md).
