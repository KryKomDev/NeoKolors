# Tutorial: Extensions & Text Utilities (`NeoKolors.Extensions`)

`NeoKolors.Extensions` is a zero-dependency helper library for ANSI-aware string manipulation, word wrapping, diacritic handling, 2D arrays, numeric clamping, and naming case conversions.

---

## 1. Prerequisites

```bash
dotnet new console -n ExtensionsTutorial
cd ExtensionsTutorial
dotnet add package NeoKolors.Extensions
```

---

## 2. ANSI-Aware String Measurement, Padding & Word Wrapping

Standard `.Length` and `.PadRight()` break when strings contain ANSI escape codes (`\e[31m...\e[0m`). `NeoKolors.Extensions.String` provides visible-character equivalents:

```csharp
using NeoKolors.Extensions;

string ansi = "\e[36mNeoKolors\e[0m";

// Strip ANSI codes and measure visible length
int visible = ansi.GetPlainLength(); // 9
string plain = ansi.GetPlain();      // "NeoKolors"

// Pad based on visible width so columns align properly
string col1 = ansi.VisiblePadRight(15);
string col2 = "\e[32mOK\e[0m".VisiblePadCenter(8);

// Word-wrap long paragraphs cleanly to 30 columns (supports multi-line & ANSI)
string paragraph = "NeoKolors brings zero-allocation ANSI layouts and flexbox containers to .NET.";
string[] lines = paragraph.Chop(30);

foreach (var line in lines)
    Console.WriteLine(line);
```

### Additional String Helpers

```csharp
string title = "hello world".Capitalize();          // "Hello World"
string roman = string.ToRoman(2026);                // "MMXXVI"
string sub   = "user@example.com".SubstringUntil("@"); // "user"
string dom   = "user@example.com".SubstringAfter("@"); // "example.com"
string inner = "[status:ok]".SubstringBetween("[", "]"); // "status:ok"
string shortTxt = "VeryLongFileName.cs".Shrink(12); // truncates with ellipsis
```

---

## 3. Character, Diacritic & Escape Utilities (`CharExtensions`)

```csharp
using NeoKolors.Extensions;

// Vowel & consonant checks (supports extended accented Latin letters)
bool isVowel = 'á'.IsVowel();         // true
bool isBasic = 'á'.IsBasicVowel();    // false
bool isExt   = 'á'.IsExtendedVowel(); // true

// Separate base letter and combining diacritic mark
var (baseChar, diacritic) = 'č'.SeparateDiacritics();

// Parse & format C-style escape sequences
bool ok = "n".TryParseEsc(out char newline); // '\n'
string escaped = '\t'.ToStringEsc();         // "\\t"
```

---

## 4. Naming Case Conversions (`UniversalNamingConvertor` & `NameConvertor`)

Convert identifiers cleanly between `CAMEL`, `PASCAL`, `SNAKE`, `SCREAMING_SNAKE`, `KEBAB`, `SPACED_CAMEL`, and `TRAIN` cases:

```csharp
using NeoKolors.Extensions;

string pascal = "my_setting_name".Convert(NamingCase.SNAKE, NamingCase.PASCAL); // "MySettingName"
string kebab  = "UserProfileId".Convert(NamingCase.PASCAL, NamingCase.KEBAB);   // "user-profile-id"
string train  = "maxRetryCount".Convert(NamingCase.CAMEL, NamingCase.TRAIN);    // "Max-Retry-Count"

// Direct fast helpers on NameConvertor
string dotCase = "MY_KEY_NAME".ToDotCase(); // "my.key.name"
```

---

## 5. 2D Array & Enumerable Helpers

`NeoKolors.Extensions.Enumerable` adds safe 2D array (`T[,]`) transformations and sequence utilities:

```csharp
using NeoKolors.Extensions;

// Allocate, fill, and safely resize a 2D character grid
var grid = new char[3, 5];
grid.Fill('.');

// SafeFill ignores out-of-bounds slices instead of throwing
grid.SafeFill('#', startX: 1, startY: 1, width: 10, height: 2);

// Resize preserves overlapping cells and fills new cells with default/value
var larger = grid.Resize(6, 8, fill: ' ');

// Sequence splitting and boundary-aware selection
var items = new[] { "A", "B", "C" };
var formatted = items.Select(
    allSelector: x => $"[{x}]",
    firstSelector: x => $"START:{x}",
    lastSelector: x => $"END:{x}"
);
```

---

## 6. Numeric & Span Helpers

```csharp
using NeoKolors.Extensions;

// Bit population count and clamping extensions
int bits    = 0b101101u.PopCount(); // 4
int clamped = 150.Clamp(0, 100);    // 100
int minOnly = (-5).BottomClamp(0);  // 0
```

---

## Next Steps

- [Extensions Overview](../../../Src/Extensions/Docs/Extensions-Overview.md)
- [String & Char Extensions](../../../Src/Extensions/Docs/String-Extensions.md)
- [2D Grid & Collection Utilities](../../../Src/Extensions/Docs/List2D.md)
- [Tutorial 4: Type-Safe Settings & XML Schemas](04-Settings-and-Configuration.md)
