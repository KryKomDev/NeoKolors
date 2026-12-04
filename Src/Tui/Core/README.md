# NeoKolors.Tui.Core

[![Build & Test](https://img.shields.io/github/actions/workflow/status/KryKomDev/NeoKolors/ci.yml?branch=main&style=for-the-badge&label=Build%20%26%20Test&labelColor=%232a313c)](https://github.com/KryKomDev/NeoKolors/actions/workflows/ci.yml) [![NuGet Version](https://img.shields.io/nuget/v/NeoKolors.Tui.Core?style=for-the-badge&labelColor=%232a313c&color=%23e051c6)](https://www.nuget.org/packages/NeoKolors.Tui.Core) [![NuGet Downloads](https://img.shields.io/nuget/dt/NeoKolors.Tui.Core?style=for-the-badge&labelColor=%232a313c&color=%23d69a00)](https://www.nuget.org/packages/NeoKolors.Tui.Core) [![License](https://img.shields.io/github/license/KryKomDev/NeoKolors?style=for-the-badge&labelColor=%232a313c&color=%2358a6ff)](https://github.com/KryKomDev/NeoKolors/blob/main/LICENSE)

`NeoKolors.Tui.Core` provides the double-buffered visual canvas, scoped rendering context, layout
primitives, border/table styles, spatial hit-testing, and reactive signals that power the NeoKolors
TUI framework.

---

## Core Features

- **Double-Buffered Drawing Surfaces**:
    - `ICharDrawer`, `ICharCanvas` & `NKCharCanvas`: 2D grid of `NKCell` values with z-index depth
      layering, clipping, and backdrop dimming (`Dim(...)` with `PopupBackdropEffect`).
    - `ICharScreen` & `NKCharScreen`: Diff-based full-screen ANSI presenter comparing back and front
      buffers to eliminate flicker.
    - `IInlineScreen` & `NKInlineScreen`: Relative-cursor inline presenter for live console widgets
      without an alternate buffer.
- **Scoped Immediate-Mode Context (`RenderContext` & `RenderScope`)**:
    - Manages a state stack (`Save`/`Restore`, `using (context.PushScope(...))`) for origin
      translation, hierarchical clipping, z-index offsets, cascading styles, and `HitMap`
      registration.
- **Layout & Reactivity Primitives**:
    - `Dimension` (`Chars`, `Percent`, `Vw`, `Vh`, `FitContent`, `Fr`, `Auto`), `Sizing`, `Spacing`,
      `LayoutContext`, `NKAlign`, `FlexDirection`, `FlexAlign`, `JustifyContent`.
    - `Signal<T>` and `Bindable<T>` for reactive UI updates.
- **Customizable Borders, Tables & Gradients**:
    - `NKBorderStyle` (`GetAscii`, `GetNormal`, `GetRounded`, `GetThick`, `GetDouble`, `GetSolid`,
      `GetInset`, `GetOutset`, etc.) and `NKTableStyle`.
    - `IColoringStrategy` (`SolidColor`, `HorizontalGradient`, `VerticalGradient`).
- **Spatial Mouse Hit-Testing (`HitMap`, `HitTarget`, `ElementMouseEventArgs`)**:
    - Tracks painted bounds, z-index, paint order, and `HitTestBehavior` (`OPAQUE`, `TRANSLUCENT`,
      `NONE`).

---

## Usage Examples

### 1. Drawing Borders & Rectangles onto an `NKCharCanvas`

```csharp
using Metriks;
using NeoKolors.Common;
using NeoKolors.Tui.Core;

var canvas = new NKCharCanvas(80, 24);
var region = new Rect2D(5, 2, 24, 6);
var border = NKBorderStyle.GetRounded(NKColor.FromRgb(0, 255, 128));

// Fill inner background and draw border
canvas.DrawRect(new AnsiChar(' ', new NKStyle(NKColor.Inherit, NKColor.FromRgb(32, 32, 32))), 6, 3, 22, 4, z: 0);
border.Draw(region, canvas, z: 1);
```

### 2. Rendering with `NKCharScreen`

```csharp
using Metriks;
using NeoKolors.Common;
using NeoKolors.Tui.Core;

var screen = new NKCharScreen(new Size2D(80, 24));
screen.Draw(new AnsiString("NeoKolors TUI Core Engine", new NKStyle(NKColor.Cyan)), 2, 1, z: 0);
screen.Render();
```
