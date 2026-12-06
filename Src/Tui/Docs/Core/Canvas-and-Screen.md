# Core Canvas, Screen & RenderContext

`NeoKolors.Tui.Core` provides the double-buffered rendering engine, scoped drawing context, and
spatial hit-map infrastructure for flicker-free terminal UIs and inline widgets.

---

## 1. Double-Buffered & Inline Rendering

```
[RenderContext] ---> [NKCharCanvas / NKCharScreen] ---> Diff ANSI Stream (Full-Screen App)
                 \-> [NKInlineScreen]              ---> Relative Cursor Stream (Inline Widgets)
```

1. **Off-Screen Canvas (`NKCharCanvas`)**: Stores a 2D array of `NKCell` entries (`Char`, `Style`,
   `NKCellFlags`) along with per-cell Z-depth tracking (`ZLayers`).
2. **Full-Screen Presenter (`NKCharScreen`)**: Implements `ICharScreen`, maintaining front and back
   buffers and emitting minimal ANSI diffs when `Render()` is called.
3. **Inline Presenter (`NKInlineScreen`)**: Implements `IInlineScreen`, tracking `RenderedHeight`
   and
   using relative cursor movements (`\e[{N}A\r`) to update output in-place inside standard
   scrollback.

---

## 2. Core Abstractions

### 2.1 `NKCell` and `NKCellFlags`

Every position in the grid holds an `NKCell` containing:

- `Char` (`char`): Character code unit (supports surrogate pairs and grapheme clusters via
  `NKCellFlags`).
- `Style` (`NKStyle`): 128-bit foreground, background, text decorations, and underline styling.
- `Flags` (`NKCellFlags`): Cell metadata (`SINGLE`, `IMAGE`, `SURROGATE`, `CLUSTER`, `TRANSPARENT`,
  etc.).

### 2.2 `ICharDrawer` & `ICharCanvas`

- **`ICharDrawer`**: Common drawing surface implemented by `NKCharCanvas`, `NKCharScreen`,
  `NKInlineScreen`, and `RenderContext`. Exposes `Draw(...)` overloads for `ICharCanvas`,
  `AnsiChar`,
  `AnsiString`, `SKImage`, plus `DrawHorizontalLine`, `DrawVerticalLine`, `DrawRect`, and `Clean()`.
- **`ICharCanvas`**: Adds `Resize(Size2D)`, `ResetZ()`, and `Dim(...)` (`PopupBackdropEffect.DIM`,
  `DITHER`, `SOLID`, `NONE`).

### 2.3 `RenderContext` & `RenderScope`

`RenderContext` wraps an `ICharCanvas` and maintains a state stack (`RenderState`) tracking:

- `Origin` (`Point2D`)
- `Clip` (`Rect2D?`) & `AllowOverflow` (`bool`)
- `ZIndex` (`int`)
- `CurrentStyle` (`NKStyle`)
- `ContextArea` (`Rect2D?`) & `HitMap` (`HitMap?`)

Use `using (context.PushScope(...))` (or `PushOffset`, `PushClip`, `PushZIndex`, `PushStyle`) so
drawing state automatically restores when the scope exits.

### 2.4 `HitMap` & `HitTarget`

During a render pass, interactive elements register bounding boxes in `context.HitMap` via
`context.RegisterHitTarget(...)` with a `HitTestBehavior` (`OPAQUE`, `TRANSLUCENT`, `NONE`).
`HitMap.HitTest(Point2D)` resolves the top-most target by `ZIndex` and `PaintOrder`.

---

## 3. Canvas Drawing & Scoped Context Example

```csharp
using Metriks;
using NeoKolors.Common;
using NeoKolors.Tui.Core;

var screen = new NKCharScreen(new Size2D(80, 25));
var context = new RenderContext(screen);

var boxRect = new Rect2D(5, 3, 35, 10);
var border  = NKBorderStyle.GetRounded(NKColor.FromRgb(0, 220, 180));

using (context.PushScope(origin: new Point2D(5, 3), clip: boxRect)) {
    context.DrawRect(
        new AnsiChar(' ', new NKStyle(NKColor.Inherit, NKColor.FromRgb(20, 24, 34))),
        1, 1, 33, 8, z: 0
    );
    border.Draw(new Rect2D(0, 0, 35, 10), context, z: 1);
    context.Draw(new AnsiString("Scoped Drawing!", new NKStyle(NKColor.White, styles: NKTextStyles.BOLD)), 3, 2, z: 2);
}

screen.Render();
```

---

## See Also

- [RenderContext & Related Structures](RenderContext-and-Rendering.md) — Full deep dive into `RenderState`, `RenderScope`, clipping, `ApplyAmbientStyle`, OSC 8 hyperlinks, `ZLayers`, `Dim`, and `HitMap`.
