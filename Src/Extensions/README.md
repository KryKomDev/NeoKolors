# NeoKolors.Extensions

[![Build & Test](https://img.shields.io/github/actions/workflow/status/KryKomDev/NeoKolors/ci.yml?branch=main&style=for-the-badge&label=Build%20%26%20Test&labelColor=%232a313c)](https://github.com/KryKomDev/NeoKolors/actions/workflows/ci.yml) [![NuGet Version](https://img.shields.io/nuget/v/NeoKolors.Extensions?style=for-the-badge&labelColor=%232a313c&color=%23e051c6)](https://www.nuget.org/packages/NeoKolors.Extensions) [![NuGet Downloads](https://img.shields.io/nuget/dt/NeoKolors.Extensions?style=for-the-badge&labelColor=%232a313c&color=%23d69a00)](https://www.nuget.org/packages/NeoKolors.Extensions) [![License](https://img.shields.io/github/license/KryKomDev/NeoKolors?style=for-the-badge&labelColor=%232a313c&color=%2358a6ff)](https://github.com/KryKomDev/NeoKolors/blob/main/LICENSE)

`NeoKolors.Extensions` is a high-performance productivity library providing utility extensions for
standard .NET and C# types. Optimized for performance and readability, it utilizes modern C#
language features (such as C# 14 Extension Types) to clean up codebases.

---

## Key Features

- **String Manipulation**:
    - Word Wrapping & Chopping
      ([String.cs](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Extensions/String.cs)):
      Chop strings into lines of maximum length without breaking words (`Chop`).
    - Text Visual Length: Calculate visible length of text by stripping ANSI escape sequences
      (`GetPlainLength`).
    - Casing Transformations: Methods for capitalizing sentences or decapitalizing initial
      characters (`Capitalize`, `CapitalizeFirst`).
- **Case Conversions (`NamingCase`)**:
    - Convert strings between standard programming cases
      via [UniversalNamingConvertor](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Extensions/UniversalNamingConvertor.cs):
        - `CAMEL` (e.g. `helloWorld`)
        - `PASCAL` (e.g. `HelloWorld`)
        - `SNAKE` (e.g. `hello_world`)
        - `SCREAMING_SNAKE` (e.g. `HELLO_WORLD`)
        - `KEBAB` (e.g. `hello-world`)
        - `SPACED_CAMEL` (e.g. `hello World`)
        - `TRAIN` (e.g. `HELLO-WORLD`)
- **Character & Diacritic Helpers**:
    - `CharExtensions` provides vowel/consonant checks (`IsVowel`, `IsConsonant`), diacritic
      splitting (`SeparateDiacritics`), and escape sequence parsing/formatting (`TryParseEsc`,
      `ToStringEsc`).
- **Collection & Grid Enhancements**:
    - Provides extension methods for collections and two-dimensional arrays
      ([Enumerable.cs](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Extensions/Enumerable.cs)),
      including `Resize`, `Fill`, `FillCount`, `SafeFill`, `ToJagged`, and `Split`.
- **Console, Numeric & Span Helpers**:
    - `ConsoleKeyInfoExtensions` (`HasCtrl`, `HasShift`, `HasAlt`, `AsString`,
      `ConsoleKeyInfo.FromChar`).
    - `Numeric` (`PopCount`, `Clamp`, `TopClamp`, `BottomClamp`, `Index`, `DClamp`).
    - `SpanExtensions` (`Concat`) and `UriExtensions` (`Uri.IsLocal`).

---

## Core Usage

### 1. Word Wrapping (Chop)

Wrap text lines while respecting word boundaries:

```csharp
using NeoKolors.Extensions;

string longParagraph = "Lorem ipsum dolor sit amet, consetetur sadipscing elitr...";

// Chops the text to lines of maximum 20 characters
string[] lines = longParagraph.Chop(20);
```

### 2. Stripping ANSI Codes

Measure the printable character length of styled ANSI strings:

```csharp
using NeoKolors.Extensions;

string coloredText = "\u001b[31mBoldRed\u001b[0m";
int visualLength = coloredText.GetPlainLength(); // Returns 7
```

### 3. Naming Conversions

Convert names dynamically across case schemes:

```csharp
using NeoKolors.Extensions;

string snakeCase = "user_profile_photo";

// Convert to PascalCase (returns "UserProfilePhoto")
string pascal = snakeCase.Convert(NamingCase.SNAKE, NamingCase.PASCAL);

// Convert to kebab-case (returns "user-profile-photo")
string kebab = snakeCase.Convert(NamingCase.SNAKE, NamingCase.KEBAB);
```