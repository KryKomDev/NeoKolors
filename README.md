<div align="center">

<h1>NeoKolors</h1>

<p><strong>A modern, high-performance C# console graphics, diagnostics, typography, and Text User Interface (TUI) ecosystem.</strong></p>

[![License](https://img.shields.io/github/license/KryKomDev/NeoKolors?style=for-the-badge&labelColor=%232a313c&color=%2358a6ff)](https://github.com/KryKomDev/NeoKolors/blob/main/LICENSE)
[![Latest Release](https://img.shields.io/github/v/release/KryKomDev/NeoKolors?include_prereleases&sort=semver&style=for-the-badge&label=Latest&labelColor=2a313c&color=e051c6)](https://github.com/KryKomDev/NeoKolors/releases)
[![Build & Test](https://img.shields.io/github/actions/workflow/status/KryKomDev/NeoKolors/ci.yml?branch=main&style=for-the-badge&label=Build%20%26%20Test&labelColor=%232a313c)](https://github.com/KryKomDev/NeoKolors/actions/workflows/ci.yml)
[![Documentation](https://img.shields.io/github/actions/workflow/status/KryKomDev/NeoKolors/docs.yml?branch=main&style=for-the-badge&label=Docs&labelColor=%232a313c)](https://krykomdev.github.io/NeoKolors/)

</div>

---

## Overview

**NeoKolors** is a modular .NET library ecosystem designed for crafting beautiful, responsive, and
high-performance terminal user interfaces, console graphics, and CLI tools. Built from the ground up
to support modern .NET (targeting .NET Standard 2.1, .NET 8, .NET 10, and preview .NET 11),
NeoKolors delivers zero-allocation patterns, native low-level terminal I/O drivers, double-buffered
rendering, flexbox layouts, scalable terminal typography, and state-driven game and application
lifecycles.

---

## Ecosystem Architecture

The NeoKolors ecosystem is organized into specialized libraries:

| Package                              | Description                                                                                                                                                                               |
|:-------------------------------------|:------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| **`NeoKolors.Common`**               | Core color models (`NKColor`, RGB TrueColor, 256 colors), bit-packed styles (`NKStyle`), Sixel raster graphics, `AnsiString`, and `AnsiStringBuilder`.                                    |
| **`NeoKolors.Console`**              | Low-level cross-platform terminal driver (Linux native `poll`/`termios`, Windows API, .NET fallback), structured logging (`NKLogger`), and stack trace formatter (`ExceptionFormatter`).  |
| **`NeoKolors.Extensions`**           | High-performance utilities: word chopping (`Chop`), plain text length calculation, 2D array grid helpers, diacritic/char helpers, and naming case converters.                             |
| **`NeoKolors.Settings`**             | Type-safe settings builder and parser engine with nested node trees, argument validation, XML/XSD support, and option merging.                                                            |
| **`NeoKolors.Tui.Core`**             | Double-buffered character canvas (`NKCharCanvas`), diff-based screen presenter (`NKCharScreen`, `NKInlineScreen`), border/table styles, profiler, and spatial hit-maps (`HitMap`).       |
| **`NeoKolors.Tui.Elements`**         | Declarative UI component tree: `Flex`, `Grid`, `Table`, `Border`, `Button`, `TextInput`, `SelectionList`, `SelectionGroup`, `Popup`, `List`, `Text`, and mouse/keyboard dispatchers.      |
| **`NeoKolors.Tui.Widgets`**          | High-level inline CLI widgets (`NKWidgets.StatusAsync`, `ProgressAsync`, `LiveAsync`, `Render`) for standard console streams without an alternate buffer.                                 |
| **`NeoKolors.Tui.Lifecycle.Core`**   | Foundation lifecycle controller (`ILifecycle`, `LifecycleController`), high-precision frame clock (`FrameClock`), fixed-timestep accumulator, and scene stack (`SceneStack<TContext>`).     |
| **`NeoKolors.Tui.Lifecycle.Apps`**   | Interactive application host (`AppLifecycleHost`), view presenter (`NKAppView`), focus tracking, and throttled/lazy rendering loop strategies.                                            |
| **`NeoKolors.Tui.Lifecycle.Inline`** | Inline terminal lifecycle host (`InlineLifecycleHost`, `InlineContext`) for live-updating widgets without full-screen alternate buffers.                                                  |
| **`NeoKolors.Tui.Lifecycle.Game2D`** | 2D terminal game loop engine (`Game2DLoop`), 2D camera viewport (`Camera2D`), and multi-stage rendering pipeline (`Render2DPipeline`).                                                    |
| **`NeoKolors.Tui.Lifecycle.Game3D`** | Planned 3D terminal graphics lifecycle and viewport architecture abstractions.                                                                                                            |
| **`NeoKolors.Tui.Fonts`**            | Terminal typography engine supporting XML V3 definitions, MessagePack binary `.nkf` compilation, Figlet fonts, and dynamic kerning.                                                       |
| **`NeoKolors.Tui.Fonts.Assets`**     | Pre-compiled built-in font assets (`Bytesized`, `Future`, `Dummy`, and FIGlet `Standard`, `Slant`, `Shadow`, `Block`) embedded as resources.                                              |
| **`NeoKolors.Tools.NKFont`**         | Global CLI tool (`nkfont`) to inspect, create, edit, compile, install, and preview custom terminal fonts.                                                                                 |

---

## Key Features

- **Blazing Fast Output Drivers**:
    - Native Linux terminal driver using direct POSIX `termios`, `poll()` asynchronous notifications,
      non-blocking I/O, and SIGWINCH signals.
    - Native Windows Console driver utilizing Win32 console input buffers (`ReadConsoleInputW`) and
      Virtual Terminal sequences.
    - SGR (1006) protocol for high-resolution terminal mouse reporting (click, move, drag, scroll
      wheel).
- **Memory-Efficient Primitives**:
    - `NKColor`: Compact 32-bit representation supporting RGB 24-bit TrueColor, standard 16 console
      colors, 256-color palette, and inherit styling.
    - `NKStyle`: Compresses foreground, background, and text styling flags (Bold, Underline, Italic,
      Strikethrough, Invert, Faint) into a 128-bit explicit layout struct.
    - `NKCharScreen`: Double-buffered screen rendering that computes character and style diffs
      between frames to output minimal ANSI sequences and eliminate screen flicker.
- **Modern Flexbox & Grid UI Tree**:
    - Declarative layout components: `Flex` with flex direction, justification, cross-axis
      alignment, and wrap; `Grid` with auto and star sizing; `Border` with multiple built-in border
      styles (Rounded, Double, Thick, Inset); `Table` with column formatting; `Button` with
      hover/pressed states; `Text` with word-wrapping.
    - Built-in `HitMap` and `ElementsMouseDispatcher` for accurate mouse event routing directly to
      UI components.
- **Decoupled Application & Game Loops**:
    - Fixed-timestep accumulator for deterministic physics or game logic (e.g. 60 ticks/sec),
      completely decoupled from variable frame render rates.
    - Throttled loop strategy with active and background FPS limits (reducing CPU usage when window
      is inactive) and thread-safe wake-up triggers.
    - Lazy rendering loop strategy for purely event-driven, zero-idle-CPU console applications.
- **Enterprise Diagnostics & Logging**:
    - Asynchronous structured logging (`NKLogger`, `NKDebug`) with binary (`.blog`) and formatted
      text outputs.
    - Beautiful unhandled exception rendering (`ExceptionFormatter`) with frame highlighting and
      clean terminal layout.

---

## Installation

Add packages to your project using the .NET CLI:

```bash
# Add common styling and console driver
dotnet add package NeoKolors.Common
dotnet add package NeoKolors.Console

# Add TUI core, elements, and application hosting
dotnet add package NeoKolors.Tui.Core
dotnet add package NeoKolors.Tui.Elements
dotnet add package NeoKolors.Tui.Lifecycle.Apps
```

Or install the `nkfont` CLI tool globally:

```bash
dotnet tool install --global NeoKolors.Tools.NKFont
```

---

## Quickstart Examples

### 1. Styled Terminal Output and Diagnostics

```csharp
using NeoKolors.Common;
using NeoKolors.Console;

// Direct colored and styled output
NKConsole.WriteLine("Hello, NeoKolors!", NKColor.FromRgb(0, 220, 180));

var style = new NKStyle(
    textColor: NKColor.FromRgb(255, 215, 0),
    backgroundColor: NKColor.FromRgb(30, 30, 40),
    styles: NKTextStyles.BOLD | NKTextStyles.UNDERLINE
);
NKConsole.WriteLine("Important Headline", style);

// Pretty exception formatting
try {
    throw new InvalidOperationException("Failed to load database credentials.");
} catch (Exception ex) {
    ExceptionFormatter.Print(ex);
}
```

---

### 2. Building an Interactive TUI Application

Here is a minimal interactive dashboard application featuring flexbox layout, reactive `Signal<T>`
state, and interactive buttons:

```csharp
using System.Text;
using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;
using NeoKolors.Tui.Lifecycle.Apps;

Console.OutputEncoding = Encoding.UTF8;

// 1. Reactive state
var counter = new Signal<int>(0);

// 2. Screen, hit map, and lifecycle host
var size = NKConsole.WindowSize;
var screen = new NKCharScreen(size.X > 0 ? size : new Size2D(80, 24));
var hitMap = new HitMap();
var mouseDispatcher = new ElementsMouseDispatcher();
var host = new AppLifecycleHost();
var loopStrategy = new ThrottledAppLoopStrategy { ActiveFps = 60 };

// 3. UI Builder
IElement BuildUi() {
    var btn = Button.FromText(
        $"  Clicks: {counter.Value} (Click Me)  ",
        onClick: _ => {
            counter.Value++;
            view.RootElement = BuildUi();
            view.Invalidate();
            loopStrategy.SignalWakeup();
        },
        normalStyle: new NKStyle(NKColor.White, NKColor.FromRgb(40, 80, 160), NKTextStyles.BOLD),
        hoverStyle: new NKStyle(NKColor.White, NKColor.FromRgb(60, 120, 240), NKTextStyles.BOLD)
    );

    var box = new Border(btn) {
        Padding = new Spacing(Dimension.Chars(1), Dimension.Chars(2)),
        Style = NKBorderStyle.GetRounded(NKColor.FromRgb(0, 220, 180))
    };

    return new Flex(
        children: new IElement[] { box },
        direction: FlexDirection.COLUMN,
        justifyContent: JustifyContent.CENTER,
        alignItems: FlexAlign.CENTER,
        sizing: new Sizing(Dimension.Chars(screen.Width), Dimension.Chars(screen.Height))
    );
}

// 4. View Presenter
var view = new NKAppView(BuildUi(), screen, hitMap);

// Wire mouse and keyboard
NKConsole.Mouse += m => {
    mouseDispatcher.Dispatch(hitMap, m);
    view.Invalidate();
    loopStrategy.SignalWakeup();
};

NKConsole.Key += k => {
    if (k.Down && (k.Key == KeyCode.ESCAPE || k.Char is 'q' or 'Q'))
        host.RequestClose();
};

// 5. Run the Application Loop
try {
    NKConsole.HideCursor();
    NKConsole.EnableAltBuffer();
    NKConsole.InputDriver.Config.MouseReportLevel = ReportedMouseEvents.ALL;
    NKConsole.StartInputInterception();
    host.Start();

    loopStrategy.Run(host, view);
} finally {
    host.Stop();
    NKConsole.StopInputInterception();
    NKConsole.DisableAltBuffer();
    NKConsole.ShowCursor();
}
```

---

### 3. Creating a 2D Terminal Game

NeoKolors includes a high-performance 2D terminal game loop engine featuring fixed-timestep updates,
frame clocks, 2D camera coordinate transforms, and modular rendering pipelines:

```csharp
using Metriks;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Lifecycle.Game2D;

var screen = new NKCharScreen(new Size2D(100, 35));
var gameLoop = new Game2DLoop {
    TargetFps = 60
};

gameLoop.Accumulator.TargetStep = TimeSpan.FromSeconds(1.0 / 60.0);
gameLoop.Camera.ViewportWidth = screen.Width;
gameLoop.Camera.ViewportHeight = screen.Height;

// Add custom rendering stages (e.g. background, entities, particles, HUD)
gameLoop.Pipeline.AddStage(new MyGameWorldStage(screen));

gameLoop.FixedUpdating += ctx => {
    // Deterministic physics / entity logic running at 60 Hz
    _ = ctx.FixedDeltaSecondsF;
};

gameLoop.Run();
```

---

## Examples

The repository includes runnable sample projects and applications under the [`Examples/`](Examples/)
directory:

- **[ExampleApp.cs](Examples/ExampleApp.cs)**: A complete, reactive TUI desktop dashboard featuring
  multi-tab navigation, data tables, responsive resizing, interactive buttons, scrolling, and
  hit-test mouse dispatching.
- **[ExampleGame2D.cs](Examples/ExampleGame2D.cs)**: *Cosmic Invaders*, a full 2D arcade terminal
  game with particle systems, wave spawners, collision physics, player starship, sound effects, and
  HUD rendering.
- **[Neofetch](Examples/Neofetch/)**: High-fidelity terminal system information display.
- **[Ascii](Examples/Ascii/)**: ASCII rendering and graphic manipulation utilities.
- **[WeekNumber](Examples/WeekNumber/)**: Calendar and date calculation utility.

To run any example:

```bash
dotnet run Examples/ExampleApp.cs
dotnet run Examples/ExampleGame2D.cs
dotnet run --project Examples/Neofetch/Neofetch.csproj
```

---

## Documentation

Full official documentation, guides, and API reference documentation are available at:
👉 **[https://krykomdev.github.io/NeoKolors/](https://krykomdev.github.io/NeoKolors/)**

---

## License

NeoKolors is open-source software licensed under the [Mozilla Public License 2.0 (MPL-2.0)](LICENSE).
Copyright &copy; 2026 KryKom.
