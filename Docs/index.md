# NeoKolors Documentation

NeoKolors is a modern, high-performance C# library ecosystem providing color utilities, console graphics, native cross-platform terminal drivers, typography engines, and a state-driven Text User Interface (TUI) framework.

---

## Learning Paths & Tutorials

Start with the structured tutorials to learn every package hands-on:

1. [**Getting Started & Package Guide**](articles/Getting-Started.md) — Installation, target frameworks, and choosing the right packages.
2. [**Colors, Styles & AnsiStrings**](articles/tutorials/01-Colors-Styles-and-AnsiStrings.md) — `NKColor`, `NKStyle`, `AnsiString`, `AnsiStringBuilder`, `PaletteGenerator`, and Sixel graphics.
3. [**Console I/O, Logging & Exceptions**](articles/tutorials/02-Console-Input-Logging-and-Exceptions.md) — `NKConsole`, keyboard/mouse input interception, `NKLogger`/`NKDebug`, and `ExceptionFormatter`.
4. [**Extensions & Text Utilities**](articles/tutorials/03-Extensions-and-Text-Utilities.md) — Word wrapping, ANSI-aware padding, diacritics, 2D grids, and case conversion.
5. [**Type-Safe Settings & XML Schemas**](articles/tutorials/04-Settings-and-Configuration.md) — `SettingsBuilder<TResult>`, `SettingsMethodGroup`, `Arguments`, and XML/XSD config.
6. [**TUI Quick-Start App**](../Src/Tui/Docs/Tutorial-Quickstart.md) — Building a reactive interactive terminal app with `Flex`, `Button`, `Signal<T>`, and `AppLifecycleHost`.
7. [**TUI Layouts, Styling & Custom Elements**](articles/tutorials/05-Tui-Layouts-Styling-and-Custom-Elements.md) — `Flex`, `Grid`, `Table`, `List`, `ScrollViewer`, `Dimension`/`Sizing`, `NKBorderStyle`, and `RenderContext`.
8. [**TUI Forms, Keyboard Focus & Popups**](articles/tutorials/06-Tui-Forms-Focus-and-Popups.md) — `TextInput`, `NumberInput`, `Slider`, `SelectionList`, `SelectionGroup`, `Dropdown`, `FocusScope`, and `PopupWindow`.
9. [**Inline Widgets & Live Console UI**](articles/tutorials/07-Inline-Widgets-and-Live-Console.md) — `NKWidgets.StatusAsync`, `ProgressAsync`, `LiveAsync`, `InlineLifecycleHost`, and `NKInlineScreen`.
10. [**2D Terminal Game Development**](articles/tutorials/08-Game2D-Development.md) — `Game2DLoop`, `Camera2D`, `Render2DPipeline`, fixed timesteps, and `Game2DSceneStack`.
11. [**Custom Terminal Fonts & Typography**](../Src/Tui/Docs/Fonts/Tutorial-Custom-Fonts.md) — XML V3 font design, `.nkf` binary compilation, `FontAtlas`, and built-in/FIGlet fonts.
12. [**nkfont CLI Workflow**](articles/tutorials/09-NKFont-CLI-Workflow.md) — Creating, editing, compiling, inspecting, previewing, and installing fonts with `nkfont`.

---

## Projects in the Ecosystem

### Core Foundation

- **NeoKolors.Common**: Common structures and classes for working with colors, ANSI escape sequences, Sixel graphics, and color palettes. Key types include `NKColor` (32-bit compact RGB TrueColor, 256 colors, inherit values) and `NKStyle` (128-bit explicit layout struct packing foreground, background, text formatting, and underline styles). It also handles immutable `AnsiString` / mutable `AnsiStringBuilder` structures, `PaletteGenerator`, and raster-to-Sixel conversion.
- **NeoKolors.Console**: Cross-platform terminal driver, low-level virtual terminal controls, asynchronous mouse and keyboard input capture, structured logging (`NKLogger`, `NKDebug`, `BinaryLogWriter`), and unhandled exception formatting (`ExceptionFormatter`). Features native Linux I/O drivers (`poll`/`termios`), native Windows Console API drivers, and managed .NET fallback drivers.
- **NeoKolors.Extensions**: High-performance extension methods for string manipulation, word wrapping (`Chop`), ANSI printable length measurement (`GetPlainLength`), diacritic/escape helpers (`CharExtensions`), 2D array grid utilities, and case conversion (`UniversalNamingConvertor`, `NameConvertor`).
- **NeoKolors.Settings**: Type-safe settings building and parsing framework. Uses a tree-based structure composed of `SettingsNode<TResult>`, `SettingsMethodGroup`, `SettingsMethodOption`, and typed `IArgument` variants with XML/XSD reader/generator support.

### TUI & Typography

- **NeoKolors.Tui.Core**: Double-buffered character canvas (`NKCharCanvas`), diff-based screen presenter (`NKCharScreen`, `NKInlineScreen`), scoped `RenderContext`, customizable border/table styles (`NKBorderStyle`, `NKTableStyle`), reactive `Signal<T>`/`Bindable<T>`, `Dimension`/`Sizing`, profiler, and spatial hit-maps (`HitMap`).
- **NeoKolors.Tui.Elements**: Declarative UI component tree: `Flex`, `Grid`, `Table`, `Border`, `List`, `Text`, `ScrollViewer`, `Button`, `TextInput`, `NumberInput`, `NumberPicker`, `Slider`, `SelectionList`, `SelectionGroup`, `SelectableItem`, `Dropdown`, `Popup`, `PopupWindow`, `SpinnerElement`, `ProgressBarElement`, `StatusElement`, plus `ElementsMouseDispatcher` and `ElementsKeyboardDispatcher`.
- **NeoKolors.Tui.Widgets**: High-level standalone inline widgets (`NKWidgets.StatusAsync`, `ProgressAsync`, `LiveAsync`, `Render`) for standard console streams without full-screen alternate buffers.
- **NeoKolors.Tui.Fonts**: Typography and text rendering engine supporting XML V3 definitions, MessagePack binary `.nkf` compilation, FIGlet fonts, and dynamic kerning.
- **NeoKolors.Tui.Fonts.Assets**: Pre-compiled built-in font assets (`Bytesized`, `Future`, `Dummy`, and FIGlet `Standard`, `Slant`, `Shadow`, `Block`) embedded as resources.
- **NeoKolors.Tui**: Metapackage combining TUI core, elements, fonts, font assets, and analyzer/generator references.

### Application & Game Lifecycles

- **NeoKolors.Tui.Lifecycle.Core**: Engine state machine (`ILifecycle`, `LifecycleController`), high-precision frame timing (`FrameClock`), fixed-timestep physics accumulator (`FixedTimestepAccumulator`), and scene stack (`SceneStack<TContext>`).
- **NeoKolors.Tui.Lifecycle.Apps**: Application hosting infrastructure (`AppLifecycleHost`), view presenter (`NKAppView`), focus tracking, and execution loop strategies (`ThrottledAppLoopStrategy`, `LazyAppLoopStrategy`).
- **NeoKolors.Tui.Lifecycle.Inline**: Inline rendering lifecycle host (`InlineLifecycleHost`, `InlineContext`) for live terminal output without alternate buffers.
- **NeoKolors.Tui.Lifecycle.Game2D**: Dedicated 2D terminal game loop engine (`Game2DLoop`), 2D camera viewport (`Camera2D`), and multi-stage rendering pipeline (`Render2DPipeline`).
- **NeoKolors.Tui.Lifecycle.Game3D**: Planned 3D terminal graphics lifecycle and viewport architecture abstractions.

### Tools & CLI

- **NeoKolors.Tools.NKFont**: Global .NET CLI tool (`nkfont`) to inspect, create, edit, compile, install, and preview custom terminal fonts.

---

## Repository and Package Availability

### GitHub Repository

The NeoKolors project is open-source and hosted on GitHub. The repository contains the source code, examples, unit tests, and the issue tracker for the library ecosystem.

* Repository URL: [https://github.com/KryKomDev/NeoKolors](https://github.com/KryKomDev/NeoKolors)

### NuGet Packages

All libraries in the NeoKolors ecosystem are published on NuGet for integration into .NET applications:

```bash
# Foundation
dotnet add package NeoKolors.Common
dotnet add package NeoKolors.Console
dotnet add package NeoKolors.Extensions
dotnet add package NeoKolors.Settings

# TUI Framework
dotnet add package NeoKolors.Tui.Core
dotnet add package NeoKolors.Tui.Elements
dotnet add package NeoKolors.Tui.Lifecycle.Apps
dotnet add package NeoKolors.Tui.Lifecycle.Game2D
dotnet add package NeoKolors.Tui.Fonts
```
