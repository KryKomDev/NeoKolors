# NeoKolors TUI Overview

The `NeoKolors.Tui` package is a state-driven, component-oriented Text User Interface (TUI)
framework for .NET. It is designed to build desktop-grade, interactive terminal applications and 2D
games with double-buffered rendering, flexbox layouts, spatial mouse hit-testing, and modular
lifecycle management.

---

## 1. Modular Architecture

The framework is composed of specialized modules:

- **`NeoKolors.Tui.Core`**: Double-buffered `NKCharCanvas`, `NKCharScreen`, and `NKInlineScreen`,
  diff-based ANSI flusher, scoped `RenderContext`, border/table styles (`NKBorderStyle`,
  `NKTableStyle`),
  layout primitives (`Dimension`, `Sizing`, `Spacing`), reactive `Signal<T>`/`Bindable<T>`, cell
  layering (`ZLayers`), profiler, and spatial hit-maps (`HitMap`).
- **`NeoKolors.Tui.Elements`**: Declarative UI components including `Flex`, `Grid`, `Table`,
  `Border`, `Button`, `TextInput`, `NumberInput`, `Slider`, `SelectionList`, `SelectionGroup`,
  `Dropdown`, `Popup`, `PopupWindow`, `ScrollViewer`, `List`, `Text`, `SpinnerElement`,
  `ProgressBarElement`, `StatusElement`, `ElementsMouseDispatcher`, and
  `ElementsKeyboardDispatcher`.
- **`NeoKolors.Tui.Widgets`**: High-level inline CLI helpers (`NKWidgets.StatusAsync`,
  `ProgressAsync`,
  `LiveAsync`, `Render`) for standard console streams.
- **`NeoKolors.Tui.Lifecycle.Core`**: State-driven lifecycle engine (`ILifecycle`,
  `LifecycleController`), high-precision frame timing (`FrameClock`), fixed-timestep physics
  accumulator (`FixedTimestepAccumulator`), and scene management (`SceneStack<TContext>`).
- **`NeoKolors.Tui.Lifecycle.Apps`**: Application hosting infrastructure (`AppLifecycleHost`,
  `NKAppView`) with throttled and lazy execution strategies.
- **`NeoKolors.Tui.Lifecycle.Inline`**: Inline rendering host (`InlineLifecycleHost`,
  `InlineContext`).
- **`NeoKolors.Tui.Lifecycle.Game2D`**: Dedicated 2D game loop, 2D camera viewport, and multi-stage
  rendering pipelines.
- **`NeoKolors.Tui.Fonts` & `Assets`**: Dynamic terminal typography engine supporting XML V3
  definitions,
  FIGlet fonts, and MessagePack binary `.nkf` assets.

---

## 2. Key Concepts

### 2.1 The Component Tree

UI screens are assembled from modular components implementing `IElement`:

- **Layout Containers**: `Flex` (row/column direction, justify content, alignment, gap),
  `Grid` (multi-row and multi-column layouts with `Dimension.Fr`, `Percent`, `Chars`, `FitContent`),
  `ScrollViewer` (clipped scrollable viewports).
- **Framing & Data**: `Border` (`NKBorderStyle`), `Table` (`NKTableStyle`), `List` (`ListPoints`).
- **Interactive & Form Controls**: `Button`, `TextInput`, `NumberInput`, `NumberPicker`, `Slider`,
  `SelectionList<T>`, `SelectionGroup`, `SelectableItem`, `Dropdown`, `DropdownButton`.
- **Overlays & Feedback**: `Popup`, `PopupWindow` (`Alert`, `Confirm`, `Prompt`), `SpinnerElement`,
  `ProgressBarElement`, `StatusElement`.
- **Text & Visuals**: `Text` (plain, `AnsiString`, reactive `Func<AnsiString>`, custom
  `IAsciiFont`).

### 2.2 Layout & Double-Buffered Rendering

Rendering operates in coordinated phases:

1. **Layout & Measure**: Containers compute child dimensions and arrange coordinates based on
   available viewport boundaries.
2. **Buffer Drawing**: Elements draw character cells and styles onto `NKCharCanvas` or
   `NKCharScreen`.
3. **Diff Flush**: `NKCharScreen` compares the back buffer against the front buffer, flushing only
   modified cells as optimized ANSI sequences to eliminate screen flicker.

### 2.3 Interactive Mouse Dispatching

1. When elements are rendered, interactive boundaries are recorded in a `HitMap`.
2. When mouse inputs are received from `NKConsole`, `ElementsMouseDispatcher` resolves the hit
   target and invokes component callbacks (`OnClick`, `OnHover`, `OnScroll`).

---

## 3. Application Lifecycle Bootstrapping

Interactive applications are hosted using `AppLifecycleHost`, `NKAppView`, and
`ThrottledAppLoopStrategy`:

```csharp
using System.Text;
using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;
using NeoKolors.Tui.Lifecycle.Apps;

Console.OutputEncoding = Encoding.UTF8;

// 1. Initialize screen, hit map, and lifecycle host
var size = NKConsole.WindowSize;
var screen = new NKCharScreen(size.X > 0 ? size : new Size2D(80, 24));
var hitMap = new HitMap();
var mouseDispatcher = new ElementsMouseDispatcher();
var host = new AppLifecycleHost();
var loopStrategy = new ThrottledAppLoopStrategy { ActiveFps = 60 };
var clicked = new Signal<bool>(false);

// 2. Build the visual UI tree
IElement BuildUi() {
    var btn = Button.FromText(
        clicked.Value ? " [ Clicked! ] " : " [ Click Me ] ",
        onClick: _ => {
            clicked.Value = true;
            view.RootElement = BuildUi();
            view.Invalidate();
            loopStrategy.SignalWakeup();
        },
        normalStyle: new NKStyle(NKColor.White, NKColor.FromRgb(40, 80, 160)),
        hoverStyle: new NKStyle(NKColor.White, NKColor.FromRgb(60, 120, 240))
    );

    var border = new Border(
        element: btn,
        style: NKBorderStyle.GetNormal(NKColor.FromRgb(0, 220, 180)),
        padding: new Spacing(Dimension.Chars(1), Dimension.Chars(2))
    );

    return new Flex(
        children: new IElement[] { border },
        direction: FlexDirection.COLUMN,
        justifyContent: JustifyContent.CENTER,
        alignItems: FlexAlign.CENTER,
        sizing: new Sizing(Dimension.Chars(screen.Width), Dimension.Chars(screen.Height))
    );
}

// 3. Connect view presenter
var view = new NKAppView(BuildUi(), screen, hitMap);

// 4. Wire mouse and keyboard inputs
NKConsole.Mouse += m => {
    mouseDispatcher.Dispatch(hitMap, m);
    view.Invalidate();
    loopStrategy.SignalWakeup();
};

NKConsole.Key += k => {
    if (k.Down && (k.Key == KeyCode.ESCAPE || k.Char is 'q' or 'Q'))
        host.RequestClose();
};

// 5. Execute application loop
try {
    NKConsole.HideCursor();
    NKConsole.EnableAltBuffer();
    NKConsole.InputDriver.Config.MouseReportLevel = ReportedMouseEvents.ALL;
    NKConsole.StartInputInterception();
    host.Start();

    loopStrategy.Run(host, view);
} finally {
    host.Stop();
    NKConsole.InputDriver.Config.MouseReportLevel = ReportedMouseEvents.NONE;
    NKConsole.StopInputInterception();
    NKConsole.DisableAltBuffer();
    NKConsole.ShowCursor();
}
```
