# Tutorial: End-to-End `nkfont` CLI Workflow (`NeoKolors.Tools.NKFont`)

`nkfont` is the official NeoKolors CLI tool for creating, editing, compiling, inspecting, previewing, and installing terminal fonts.

---

## 1. Installing `nkfont`

Install globally from NuGet (or run locally from `Tools/NKFont`):

```bash
dotnet tool install --global NeoKolors.Tools.NKFont
```

Verify installation:

```bash
nkfont --help
```

---

## 2. Scaffolding a New XML V3 Font (`nkfont new`)

Create a new font project directory with XML V3 templates (`manifest.xml`, `config.xml`, `map.xml`, and glyph files):

```bash
nkfont new ./my-font MyAwesomeFont
```

Useful options:
- `-a` / `--all-ascii`: Pre-scaffold glyph definitions for all standard ASCII printable characters.
- `-f` / `--force`: Overwrite existing files in the target directory.

---

## 3. Editing Glyphs Visually (`nkfont edit`)

Launch the built-in interactive terminal glyph editor:

```bash
nkfont edit ./my-font
```

(Alias: `nkfont editor ./my-font`)

---

## 4. Compiling XML V3 to Binary `.nkf` (`nkfont compile`)

Compile your XML font directory or manifest into a compact MessagePack `.nkf` binary for fast runtime loading:

```bash
nkfont compile ./my-font/manifest.xml ./MyAwesomeFont.nkf
```

---

## 5. Inspecting Font Metadata and Individual Glyphs

Inspect font info, metrics, and glyph list:

```bash
nkfont inspect-font ./MyAwesomeFont.nkf
# Or inspect only metadata / only glyphs:
nkfont font ./MyAwesomeFont.nkf --only-meta
nkfont font ./MyAwesomeFont.nkf --only-glyphs
```

Inspect a specific glyph's raster cells and alignment anchors:

```bash
nkfont inspect-glyph ./MyAwesomeFont.nkf A
# Alias:
nkfont glyph ./MyAwesomeFont.nkf A --only-glyph
```

---

## 6. Previewing Styled Banners (`nkfont display`)

Render sample text directly in your terminal with alignment, wrapping, spacing, gradients, and proportions:

```bash
# Built-in font with horizontal gradient
nkfont display Bytesized "NEOKOLORS" --hgrad "#00dcb4,#5400ff" -a center

# Compiled .nkf or FIGlet font with custom width, wrapping, and justification
nkfont display ./MyAwesomeFont.nkf "Hello World" --width 60 --word-wrap word --justify
```

---

## 7. Installing, Listing & Managing Stored Fonts

Install compiled `.nkf` or `.flf` (FIGlet) fonts into your local user font store (`AppData/NeoKolors/NKFont/Fonts`) so you can reference them by name anywhere:

```bash
# Install a font (alias: add)
nkfont install ./MyAwesomeFont.nkf

# List all built-in and locally installed fonts
nkfont list

# Preview by installed name
nkfont display MyAwesomeFont "Installed!"

# Uninstall a stored font (alias: remove)
nkfont uninstall MyAwesomeFont

# Clean temporary tool logs
nkfont clean-logs
```

---

## Next Steps

- [nkfont CLI Reference](../../../Tools/NKFont/README.md)
- [Custom Terminal Fonts Tutorial](../../../Src/Tui/Docs/Fonts/Tutorial-Custom-Fonts.md)
- [XML Font Definition Config](../../../Src/Tui/Docs/Fonts/Xml/Xml-Font-Definition-Config.md)
