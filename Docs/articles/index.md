# Articles & Documentation Guides

Welcome to the NeoKolors documentation library. Here you will find step-by-step tutorials, architectural deep dives, and reference guides for every package in the ecosystem.

---

## Tutorials

Learn every part of NeoKolors with practical, runnable examples:

1. [**Colors, Styles & AnsiStrings**](tutorials/01-Colors-Styles-and-AnsiStrings.md): Working with `NKColor`, `NKStyle`, `NKUnderlineStyle`, `AnsiString`, `AnsiStringBuilder`, `PaletteGenerator`, and Sixel images.
2. [**Console Input, Logging & Exceptions**](tutorials/02-Console-Input-Logging-and-Exceptions.md): Mastering `NKConsole`, mouse/keyboard events, terminal queries, `NKLogger`/`NKDebug`, and `ExceptionFormatter`.
3. [**Extensions & Text Utilities**](tutorials/03-Extensions-and-Text-Utilities.md): Word wrapping (`Chop`), ANSI-aware padding, `CharExtensions`, 2D array helpers, and naming case conversions.
4. [**Type-Safe Settings & XML Schemas**](tutorials/04-Settings-and-Configuration.md): Building validated configuration trees with `SettingsBuilder<TResult>`, `SettingsMethodGroup`, `Arguments`, and XML/XSD schemas.
5. [**TUI Quick-Start App**](../../Src/Tui/Docs/Tutorial-Quickstart.md): Building a reactive interactive counter dashboard with `Flex`, `Button`, `Signal<T>`, and `AppLifecycleHost`.
6. [**TUI Layouts, Styling & Custom Elements**](tutorials/05-Tui-Layouts-Styling-and-Custom-Elements.md): Mastering `Flex`, `Grid`, `Table`, `List`, `ScrollViewer`, `Dimension`/`Sizing`, `NKBorderStyle`, `IColoringStrategy`, and custom `IElement` rendering via `RenderContext`.
7. [**TUI Forms, Keyboard Focus & Popups**](tutorials/06-Tui-Forms-Focus-and-Popups.md): Using `TextInput`, `NumberInput`, `Slider`, `SelectionList`, `SelectionGroup`, `Dropdown`, `ElementsKeyboardDispatcher`, `FocusScope`, and modal `PopupWindow`s.
8. [**Inline Widgets & Live Console UI**](tutorials/07-Inline-Widgets-and-Live-Console.md): Running non-blocking status spinners, progress bars, and live-updating blocks with `NKWidgets` and `InlineLifecycleHost`.
9. [**2D Terminal Game Development**](tutorials/08-Game2D-Development.md): Building fixed-timestep games with `Game2DLoop`, `Camera2D`, `Render2DPipeline`, and `Game2DSceneStack`.
10. [**Custom Terminal Fonts**](../../Src/Tui/Docs/Fonts/Tutorial-Custom-Fonts.md): Designing XML V3 fonts, compiling `.nkf` binaries, and using built-in/FIGlet fonts.
11. [**nkfont CLI Workflow**](tutorials/09-NKFont-CLI-Workflow.md): End-to-end font creation, editing, inspection, rendering, and installation using `nkfont`.

---

## Documentation Sections

### 1. Foundation Architecture
- [**Getting Started**](Getting-Started.md): Package selection guide, setup, and native driver overview.
- [**Solution Project Structure**](Project-Structure.md): Complete dependency graph, project responsibilities, and architecture overview.

### 2. NeoKolors.Common
- [**Common Overview**](../../Src/Common/Docs/Common-Overview.md): Primitives, structures, and utilities for console colors, styles, and graphics.
- [**NKColor Deep Dive**](../../Src/Common/Docs/NKColor.md): 32-bit compact RGB TrueColor, 256-color palette, interpolation, and default console colors.
- [**NKStyle & NKUnderlineStyle**](../../Src/Common/Docs/NKStyle.md): 128-bit explicit layout struct packing foreground, background, text styles, and underline styles.
- [**Sixel Graphics**](../../Src/Common/Docs/SixelConverter.md): Encoding pixel image data directly into terminal Sixel byte streams.
- [**Color Palettes & Generator**](../../Src/Common/Docs/NKPalette.md): Built-in `NKPalettes`, `PaletteGenerator`, and `NKPaletteResolver`.
- [**NKConsoleColor**](../../Src/Common/Docs/NKConsoleColor.md): 256-color palette mapping, 6x6x6 color cube, and grayscale ramps.
- [**Text Styles & StringEffects**](../../Src/Common/Docs/TextStyles.md): `NKTextStyles` flags and `StringEffects` inline extension helpers.
- [**AnsiString & AnsiStringBuilder**](../../Src/Common/Docs/Eng/Ansi-String.md): Parsing and mutating styled ANSI text without breaking layout boundaries.
- [**Binary Serialization Guide**](../../Src/Common/Docs/Serialization-Guide.md): Protobuf serialization and surrogates for bit-packed structs.

### 3. NeoKolors.Console
- [**Console Architecture & Drivers**](../../Src/Console/Docs/Console-Overview.md): Native Linux (`poll`/`termios`), Windows (`kernel32.dll`), and managed fallback terminal drivers.
- [**Driver Deep Dive**](../../Src/Console/Driver/Drivers.md): Low-level driver interfaces, asynchronous input loops, SGR 1006 mouse protocols, and SIGWINCH resizing.
- [**Logging & Diagnostics**](../../Src/Console/Docs/Logging.md): Asynchronous structured logging (`NKLogger`, `NKDebug`, `BinaryLogWriter`).
- [**Exception Formatting**](../../Src/Console/Docs/Exception-Formatter.md): Visualizing unhandled crash stack traces with clean highlighting.
- [**NKConsole API Reference**](../../Src/Console/Docs/NKConsole.md): Virtual terminal toggles, alternate screen buffer, VT queries, and input events.
- [**NKLogger Detailed**](../../Src/Console/Docs/NKLogger.md): In-depth logger documentation and architecture.
- [**Logger Configuration**](../../Src/Console/Docs/LoggerConfig.md): Configuring log writers (`AnsiLoggerConfig`, `TextLoggerConfig`, `LogIndentationConfig`).
- [**Log File Configuration**](../../Src/Console/Docs/LogFileConfig.md): Datetime partitioning, replace, and append log file strategies.

### 4. NeoKolors.Extensions
- [**Extensions Overview**](../../Src/Extensions/Docs/Extensions-Overview.md): Productivity extension methods for standard .NET types.
- [**2D Grid & Collection Utilities**](../../Src/Extensions/Docs/List2D.md): 2D array helpers (`Enumerable`) and `Metriks.List2D<T>`.
- [**String & Char Extensions**](../../Src/Extensions/Docs/String-Extensions.md): Word wrapping (`Chop`), ANSI measurement, diacritics, and case conversions.

### 5. NeoKolors.Settings
- [**Settings Overview**](../../Src/Settings/Docs/Settings-Overview.md): Type-safe configuration builder framework (`SettingsBuilder<TResult>`, `SettingsMethodGroup`, `Arguments`, XML/XSD).

### 6. NeoKolors.TUI, Elements & Widgets
- [**TUI Overview**](../../Src/Tui/Docs/Tui-Overview.md): State-driven Text User Interface architecture.
- [**Core Canvas, Screen & RenderContext**](../../Src/Tui/Docs/Core/Canvas-and-Screen.md): Double-buffered `NKCharCanvas`, `NKCharScreen`, `NKInlineScreen`, `RenderContext`, and `HitMap`.
- [**RenderContext & Related Structures**](../../Src/Tui/Docs/Core/RenderContext-and-Rendering.md): Deep dive into `RenderState`, `RenderScope`, clipping, style cascading, OSC 8 links, `ZLayers`, `Dim`, and `HitMap` staging.
- [**Styling, Borders & Coloring**](../../Src/Tui/Docs/Styles/Styling-System.md): `NKBorderStyle`, `NKTableStyle`, `IColoringStrategy`, `Dimension`, `Sizing`, and `Spacing`.
- [**Elements Suite**](../../Src/Tui/Elements/README.md): Complete guide to layout, form, focus, and overlay elements.
- [**Elements Hierarchy Spec**](../../Src/Tui/Docs/Elements/Type-Hierarchy.md): Element interfaces (`IElement`, `IFocusableElement`, `IFocusGroup`, `ITickableElement`) and dispatchers.
- [**Layout Computation Methods**](../../Src/Tui/Docs/Layout/Layout-Computation-Methods.md): Measuring and arranging visual trees.
- [**Layout Computation Phases**](../../Src/Tui/Docs/Layout/Layout-Computation-Phases.md): Detailed layout evaluation lifecycle.
- [**Widgets Suite**](../../Src/Tui/Widgets/README.md): High-level inline CLI widgets (`NKWidgets`).
- [**Generators & Analyzers**](../../Src/Tui/Generators/README.md): Status of `NeoKolors.Tui.Generators`.

### 7. Lifecycle Framework
- [**Core Lifecycle & FrameClock**](../../Src/Tui/Lifecycle/Core/README.md): State controller, high-precision frame timing, fixed-timestep physics accumulator, and `SceneStack<TContext>`.
- [**Application Hosting & Loop Strategies**](../../Src/Tui/Lifecycle/Apps/README.md): Host lifecycle, window focus management, view presenter, and throttled/lazy loop strategies.
- [**Application Lifecycle Guide**](../../Src/Tui/Docs/Application/Application-Lifecycle.md): Full app lifecycle walk-through and event hooks.
- [**Inline Lifecycle Host**](../../Src/Tui/Lifecycle/Inline/README.md): `InlineLifecycleHost` and `InlineContext` for live inline output.
- [**2D Game Loop Engine**](../../Src/Tui/Lifecycle/Game2D/README.md): 2D arcade terminal game loop, 2D camera viewport, and multi-stage rendering pipelines.
- [**3D Architecture Plan**](../../Src/Tui/Lifecycle/Game3D/Game3D-Architecture-Plan.md): Technical plan for 3D terminal graphics pipeline and viewport management.

### 8. Typography & Fonts Engine
- [**Fonts Engine Overview**](../../Src/Tui/Docs/Fonts/Fonts-Overview.md): Terminal typography with XML V3 fonts, FIGlet, and MessagePack `.nkf` binaries.
- [**Built-in Font Assets**](../../Src/Tui/Fonts/Assets/README.md): Embedded `.nkf` and FIGlet fonts via `AssetsProvider`.
- [**Builtin Font Compilation Pipeline**](../../Src/Tui/Docs/Fonts/Engineering/Builtin-Font-Compilation.md): Build-time font embedding into `NeoKolors.Tui.Fonts.Assets`.
- [**Font Rendering Pipeline**](../../Src/Tui/Docs/Fonts/Engineering/Font-Rendering.md): Measuring, alignment, placement, and styling.
- [**String Tokenization**](../../Src/Tui/Docs/Fonts/Engineering/String-Tokenization.md): Resolving letter tokens and multi-character ligatures.
- [**XML Font Configuration**](../../Src/Tui/Docs/Fonts/Xml/Xml-Font-Definition-Config.md): Metric configurations and defaults.
- [**XML Font Mapping**](../../Src/Tui/Docs/Fonts/Xml/Xml-Font-Definition-Mapping.md): Character mapping, ligatures, and compound glyphs.
- [**XML Glyph Properties**](../../Src/Tui/Docs/Fonts/Xml/Xml-Glyph-Definition-Properties.md): Masking, alignment points, and anchor replacements.

### 9. Tools & CLI
- [**nkfont CLI Tool Guide**](../../Tools/NKFont/README.md): Command-line utility to create, edit, compile, inspect, install, and preview custom terminal fonts.
