# Solution Project Structure

This document details the architectural project structure, dependencies, and responsibilities across the entire NeoKolors solution.

---

## Dependency Graph

```mermaid
flowchart TD
    subgraph Foundation ["Core Foundation"]
        ext["NeoKolors.Extensions"]
        common["NeoKolors.Common"]
        con["NeoKolors.Console"]
        set["NeoKolors.Settings"]
    end

    subgraph TuiCore ["TUI & Typography"]
        tc["NeoKolors.Tui.Core"]
        elem["NeoKolors.Tui.Elements"]
        tf["NeoKolors.Tui.Fonts"]
        tfa["NeoKolors.Tui.Fonts.Assets"]
        gen["NeoKolors.Tui.Generators"]
        tui["NeoKolors.Tui (Meta)"]
        wid["NeoKolors.Tui.Widgets"]
    end

    subgraph Lifecycle ["Lifecycle Engines"]
        lc["NeoKolors.Tui.Lifecycle.Core"]
        la["NeoKolors.Tui.Lifecycle.Apps"]
        li["NeoKolors.Tui.Lifecycle.Inline"]
        lg2["NeoKolors.Tui.Lifecycle.Game2D"]
        lg3["NeoKolors.Tui.Lifecycle.Game3D"]
    end

    subgraph Tools ["Tools & CLI"]
        nkfont["NeoKolors.Tools.NKFont (CLI)"]
    end

    common --> ext
    con --> common
    con --> ext
    set --> common
    set --> ext

    tc --> con
    tc --> common
    tc --> ext

    elem --> tc
    elem --> tf
    elem --> tfa
    elem --> con
    elem --> common
    elem --> ext

    tf --> tc
    tf --> common
    tf --> ext
    tfa --> tf

    lc --> common
    la --> lc
    la --> tc
    la --> elem

    li --> lc
    li --> tc
    li --> elem

    lg2 --> lc
    lg2 --> tc
    lg2 --> common

    lg3 --> lc
    lg3 --> common

    wid --> li
    wid --> lc
    wid --> elem
    wid --> tc
    wid --> con
    wid --> common
    wid --> ext

    tui --> elem
    tui --> tc
    tui --> tf
    tui --> tfa
    tui --> gen
    tui --> common
    tui --> con

    nkfont --> tf
    nkfont --> con
    nkfont --> common
```

---

## Project Responsibilities

### Foundation Libraries

1. **`NeoKolors.Extensions`**:
   Zero-dependency utility extension library providing high-performance word wrapping (`Chop`), ANSI string visual measuring, 2D array grid utilities, diacritic/escape helpers (`CharExtensions`), span helpers, and case conversions (`UniversalNamingConvertor`, `NameConvertor`).
2. **`NeoKolors.Common`**:
   Core primitives for console coloring and styling: `NKColor` (32-bit compact RGB TrueColor, 256 colors), `NKStyle` (128-bit explicit layout struct), `NKUnderlineStyle`, `NKPalette`, `PaletteGenerator`, Sixel raster image converter, `AnsiString`, and `AnsiStringBuilder`.
3. **`NeoKolors.Console`**:
   Low-level cross-platform terminal driver:
   - Native Linux driver using POSIX `termios` and `poll()` non-blocking asynchronous event loops.
   - Native Windows Console API driver with Virtual Terminal sequence handling.
   - Managed fallback driver.
   - SGR 1006 mouse protocol support.
   - Structured logging (`NKLogger`, `NKDebug`, binary `.blog` and text/ANSI outputs).
   - Pretty exception formatting (`ExceptionFormatter`).
4. **`NeoKolors.Settings`**:
   Type-safe configuration engine featuring nested settings nodes (`SettingsNode<TResult>`), method groups (`SettingsMethodGroup`), argument validation (`IArgument`), XML/XSD reader/generator support, and option merging.

---

### TUI & Typography Libraries

5. **`NeoKolors.Tui.Core`**:
   Double-buffered `NKCharCanvas`, `NKCharScreen`, and `NKInlineScreen`, diff-based ANSI flusher, scoped `RenderContext`, border/table styles (`NKBorderStyle`, `NKTableStyle`), layout primitives (`Dimension`, `Sizing`, `Spacing`), reactivity (`Signal<T>`, `Bindable<T>`), Z-index layering (`ZLayers`), profiler, and spatial hit-maps (`HitMap`).
6. **`NeoKolors.Tui.Elements`**:
   Component tree: `Flex`, `Grid`, `Table`, `Border`, `List`, `Text`, `ScrollViewer`, `Button`, `TextInput`, `NumberInput`, `NumberPicker`, `Slider`, `SelectionList`, `SelectionGroup`, `SelectableItem`, `Dropdown`, `Popup`, `PopupWindow`, `SpinnerElement`, `ProgressBarElement`, `StatusElement`, mouse routing (`ElementsMouseDispatcher`), and keyboard focus management (`ElementsKeyboardDispatcher`, `FocusScope`).
7. **`NeoKolors.Tui.Widgets`**:
   Standalone inline widget helpers (`NKWidgets.StatusAsync`, `ProgressAsync`, `LiveAsync`, `Render`) for standard console streams without full-screen TUI apps.
8. **`NeoKolors.Tui.Fonts`**:
   Terminal typography engine: XML V3 font deserializer, MessagePack binary `.nkf` compiler, FIGlet font parsing, and dynamic kerning.
9. **`NeoKolors.Tui.Fonts.Assets`**:
   Dedicated embedded asset assembly containing pre-compiled `.nkf` fonts (`Bytesized`, `Future`, `Dummy`) and FIGlet fonts (`Standard`, `Slant`, `Shadow`, `Block`).
10. **`NeoKolors.Tui.Generators`**:
    Roslyn analyzer/source-generator project referenced by `NeoKolors.Tui` (currently houses `NKXAML001`–`NKXAML004` diagnostic placeholders).
11. **`NeoKolors.Tui`**:
    Metapackage referencing `Core`, `Elements`, `Fonts`, `Fonts.Assets`, and `Generators`.

---

### Lifecycle Libraries

12. **`NeoKolors.Tui.Lifecycle.Core`**:
    Engine state machine (`ILifecycle`, `LifecycleController`), high-precision frame timing (`FrameClock`), fixed-timestep physics accumulator (`FixedTimestepAccumulator`), and scene stack (`SceneStack<TContext>`).
13. **`NeoKolors.Tui.Lifecycle.Apps`**:
    Interactive application host (`AppLifecycleHost`), view presenter (`NKAppView`), focus tracking, and execution loop strategies (`ThrottledAppLoopStrategy`, `LazyAppLoopStrategy`).
14. **`NeoKolors.Tui.Lifecycle.Inline`**:
    Inline rendering lifecycle host (`InlineLifecycleHost`, `InlineContext`) driving live-updating elements via `NKInlineScreen`.
15. **`NeoKolors.Tui.Lifecycle.Game2D`**:
    Dedicated 2D terminal game loop engine (`Game2DLoop`), 2D camera viewport (`Camera2D`), scene stack (`Game2DSceneStack`), and multi-stage rendering pipeline (`Render2DPipeline`).
16. **`NeoKolors.Tui.Lifecycle.Game3D`**:
    Planned 3D terminal rendering pipeline architecture and viewport management abstractions.

---

### CLI Tools

17. **`NeoKolors.Tools.NKFont`**:
    Global .NET CLI tool (`nkfont`) to create, edit, compile, inspect, install, and preview custom terminal fonts.
