# RenderContext & Related Rendering Structures

`RenderContext` is the immediate-mode rendering hub of `NeoKolors.Tui.Core`. Every `IElement` receives a `RenderContext` in `Render(RenderContext context, Size2D parent)` to translate coordinates, clip drawing regions, layer Z-depths, cascade ambient styles and OSC 8 hyperlinks, dim backdrops, and register interactive mouse regions into a `HitMap`.

---

## 1. Architecture & Related Structures

```mermaid
flowchart LR
    RC["RenderContext<br/>(implements ICharDrawer)"] --> Stack["Stack&lt;RenderState&gt;<br/>+ CurrentState"]
    RC --> Scope["RenderScope<br/>(IDisposable depth guard)"]
    RC --> Canvas["ICharCanvas<br/>(NKCharCanvas / NKCharScreen / NKInlineScreen)"]
    RC --> HM["HitMap<br/>(staging + active HitTargets)"]
    Canvas --> Grid["2D NKCell Grid<br/>(Char, Style, Flags, LinkUrl)"]
    HM --> Target["HitTarget<br/>(GlobalBounds, ZIndex, PaintOrder, Behavior)"]
```

| Type | Kind | Namespace | Role |
| :--- | :--- | :--- | :--- |
| **`RenderContext`** | `class : ICharDrawer` | `NeoKolors.Tui.Core` | Stateful scoped drawing context wrapping an `ICharCanvas` and optional `HitMap`. |
| **`RenderState`** | `readonly record struct` | `NeoKolors.Tui.Core` | Immutable snapshot stored on the context's state stack (`Origin`, `Clip`, `ZIndex`, `Style`, `AllowOverflow`, `ContextArea`, `LinkUrl`). |
| **`RenderScope`** | `readonly struct : IDisposable` | `NeoKolors.Tui.Core` | Stack-allocated scope token returned by `Save()` / `Push*()` / `With*()` that unwinds the stack on `Dispose()`. |
| **`ICharDrawer`** | `interface` | `NeoKolors.Tui.Core` | Common cell/line/rect/string/image drawing contract implemented by `RenderContext` and all canvases/screens. |
| **`ICharCanvas`** | `interface : ICharDrawer, IDisposable` | `NeoKolors.Tui.Core` | Underlying 2D `NKCell` buffer supporting `Resize`, `ResetZ`, `Dim`, ambient style, and hyperlink URLs. |
| **`NKCharCanvas` / `NKCharScreen` / `NKInlineScreen`** | `class` | `NeoKolors.Tui.Core` | In-memory canvas, full-screen diffing presenter, and inline relative-cursor presenter. |
| **`NKCell` & `NKCellFlags`** | `readonly record struct` / `enum` | `NeoKolors.Tui.Core` | Per-cell character, `NKStyle`, cluster/surrogate/image flags, and `LinkUrl`. |
| **`ZLayers` & `ZIndex`** | `static class` / `readonly record struct` | `NeoKolors.Tui.Core` | Named layer baselines (`0`–`30,000`) and absolute/relative Z-index wrapper. |
| **`PopupBackdropEffect`** | `enum` | `NeoKolors.Tui.Core` | Backdrop visual treatment (`DIM`, `FAINT`, `DITHER`, `SOLID`, `NONE`) used by `Dim(...)`. |
| **`HitMap`, `HitTarget`, `HitTestBehavior`** | `class` / `class` / `enum` | `NeoKolors.Tui.Core` | Double-buffered (staging/commit) spatial index for mouse raycasting and occlusion. |
| **`ElementMouseEventArgs`** | `class` | `NeoKolors.Tui.Core` | Dispatched pointer event carrying `GlobalPosition`, `LocalPosition`, `Target`, and `Handled`. |
| **`LayoutContext`** | `readonly record struct` | `NeoKolors.Tui.Core` | Companion measurement context (`Parent`, `Screen`) passed to `IElement.Measure(LayoutContext)`. |

---

## 2. `RenderState`: What Lives on the Stack

Each entry pushed onto `RenderContext`'s internal `Stack<RenderState>` is an immutable `RenderState` record struct:

| Property | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| **`Origin`** | `Point2D` | `Point2D.Zero` | Current local-to-canvas translation offset in global canvas coordinates. |
| **`Clip`** | `Rect2D?` | `null` | Active clipping rectangle in **global** canvas coordinates (`null` = bounded only by `CanvasBounds`). |
| **`ZIndex`** | `int` | `0` | Base z-index added to every `Draw(..., z)` call and recorded onto registered `HitTarget`s. |
| **`Style`** | `NKStyle` | `NKStyle.Default` | Ambient base style merged with drawn characters/strings via `ApplyAmbientStyle`. |
| **`AllowOverflow`** | `bool` | `false` | When `true`, bypasses `Clip` and `ContextArea` checks (still bounded by physical canvas dimensions). |
| **`ContextArea`** | `Rect2D?` | `null` | Designated element content bounds in global canvas space. |
| **`LinkUrl`** | `string?` | `null` | Active OSC 8 terminal hyperlink URL attached to drawn cells/strings in this scope. |

You can inspect these directly via `context.CurrentState` or convenience properties on `RenderContext` (`Origin`, `Clip`, `ZIndex`, `CurrentStyle`, `AllowOverflow`, `ContextArea`, `CanvasSize`, `CanvasBounds`, `StateDepth`, `SaveCount`).

---

## 3. `RenderScope` & Safe Stack Unwinding

`RenderContext` uses a **stack-allocated `readonly struct` (`RenderScope`)** rather than heap-allocated `IDisposable` objects:

```csharp
public readonly struct RenderScope : IDisposable {
    private readonly RenderContext _context;
    private readonly int           _expectedDepth;

    public void Dispose() {
        if (_context != null && _context.StateDepth >= _expectedDepth)
            _context.RestoreToDepth(_expectedDepth - 1);
    }
}
```

Because `RenderScope` records `_expectedDepth`:
- Normal `using (context.PushScope(...))` blocks pop exactly one frame on exit.
- If an inner scope forgot to pop or threw an exception before restoring, disposing an outer `RenderScope` unwinds cleanly via `RestoreToDepth(_expectedDepth - 1)` without corrupting the rest of the render tree.
- You can also manage frames imperatively with `Save()`, `Restore()` (throws `InvalidOperationException` if empty), `RestoreToDepth(int)`, and `Reset()`.

---

## 4. Scoped State Modifiers (`Push*` and `With*`)

Every `Push*` method calls `Save()` first, mutates `_current`, and returns a `RenderScope`. Fluent `With*` aliases are provided for every modifier.

| Method (`Push*`) | Fluent Alias (`With*`) | Behavior |
| :--- | :--- | :--- |
| `PushScope(offset, clip, zIndex, style, allowOverflow, contextArea, intersectClip = true, linkUrl)` | — | Applies multiple overrides at once. `offset` adds to `Origin`; `clip` & `contextArea` are translated by the **new** origin; `clip` intersects with the parent clip unless `intersectClip: false`; `style` overlays via `_current.Style.With(style.Value)`. |
| `PushOffset(Point2D)` / `(int dx, int dy)` | `WithOffset(...)` | Adds relative translation to `Origin`. |
| `PushOrigin(Point2D)` | `WithOrigin(...)` | Sets an **absolute** canvas origin. |
| `PushClip(Rect2D localClip, bool intersect = true)` | `WithClip(...)` | Translates `localClip` by `_current.Origin` and intersects with active clip (or replaces if `intersect: false`). |
| `PushGlobalClip(Rect2D globalClip, bool intersect = true)` | `WithGlobalClip(...)` | Applies a clip already in global canvas coordinates. |
| `PushUnclipped()` / `AllowOverflowScope(bool = true)` | `WithUnclipped()` / `WithOverflow(bool = true)` | Toggles `AllowOverflow`. |
| `PushZIndex(int)` | `WithZIndex(int)` | Sets an absolute `ZIndex` on the context. |
| `PushZIndexDelta(int)` | — | Adds `delta` to the current `ZIndex`. |
| `PushStyle(NKStyle, bool overrideCurrent = true)` | `WithStyle(NKStyle)` | Merges `_current.Style.With(style)` (or replaces if `overrideCurrent: false`). |
| `PushForeground(NKColor)` / `PushBackground(NKColor)` / `PushTextStyle(NKTextStyles)` | `WithForeground` / `WithBackground` / `WithTextStyle` | Updates a single channel of `CurrentStyle`. |
| `PushLink(string? url)` | `WithLink(string?)` | Sets (or clears with `null`) the active OSC 8 hyperlink URL. |
| `PushGlobal()` | `WithGlobal()` | Resets `Origin = Zero`, `Clip = null`, `AllowOverflow = true`, `Style = default`, `LinkUrl = null` (keeps `ZIndex`). |
| `PushElementContext(elementBounds, contentArea, zIndex = 0, clipToContent = false, allowOverflow = false)` | — | Sets `Origin = elementBounds.Lower + contentArea.Lower`, `ContextArea = contentArea + elementBounds.Lower`, optional content clip, and `ZIndex`. |

---

## 5. Coordinate Spaces, Clipping & Visibility

`RenderContext` separates **local element coordinates** (where `(0, 0)` is the element's top-left corner) from **global canvas coordinates**:

- **Conversions**: `ToCanvas(Point2D)` / `ToCanvas(Rect2D)` add `_current.Origin`; `ToLocal(Point2D)` / `ToLocal(Rect2D)` subtract `_current.Origin`.
- **Effective Clip**: `GetEffectiveClip()` returns `CanvasBounds` when `AllowOverflow == true` or `Clip == null`, or `IntersectAreas(CanvasBounds, Clip.Value)` otherwise.
- **Visibility Queries**: `IsPointVisible(localX, localY)` and `IsCanvasPointVisible(canvasX, canvasY)` verify both physical canvas bounds (`0..Width`, `0..Height`) and active `Clip` (when `AllowOverflow == false`).
- **Primitive Clipping**:
  - `Draw(AnsiChar, ...)` skips cells outside `IsCanvasPointVisible`.
  - `Draw(AnsiString, ...)` splits multi-line strings on `\n` and slices each visible row horizontally (`Substring(startCol, visibleLength)`) before writing to `_canvas`.
  - `DrawVerticalLine`, `DrawHorizontalLine`, and `DrawRect` clamp spans against `GetEffectiveClip()`.
  - `Draw(ICharCanvas, ...)` and `Draw(SKImage, ...)` forward translated origin and `_current.ZIndex + z` to `_canvas`.

---

## 6. Ambient Style Cascading & OSC 8 Hyperlinks

When drawing an `AnsiChar` or `AnsiString` inside a styled scope, `RenderContext` resolves colors using `ApplyAmbientStyle(NKStyle ambient, NKStyle style)`:

- If `ambient == NKStyle.Default`, `style` is used unchanged.
- If `style == NKStyle.Default`, `ambient` is used directly.
- Otherwise, `NKColor.Default` on the drawn foreground or background is treated as `NKColor.Inherit` when the ambient style specifies a non-default color, allowing inner text to inherit container backgrounds and text colors without losing explicit overrides.

When `LinkUrl` is non-null (via `PushLink("https://...")` or `PushScope(linkUrl: ...)`), `Draw` passes the URL to `_canvas`, populating `NKCell.LinkUrl` so `NKCharScreen` emits OSC 8 hyperlink sequences in compliant terminals.

---

## 7. Z-Index Layering (`ZLayers` & `ZIndex`)

`ZLayers` defines standard baseline priorities so overlays render above base content consistently:

| Constant | Value | Typical Usage |
| :--- | :--- | :--- |
| `ZLayers.BACKGROUND` | `0` | Canvas backdrop, wallpapers, root fills |
| `ZLayers.CONTENT` | `1_000` | Standard UI elements |
| `ZLayers.ELEVATED` | `2_000` | Focused panels, floating windows |
| `ZLayers.POPUP` | `10_000` | `Dropdown` menus, context menus |
| `ZLayers.MODAL` | `20_000` | `Popup` / `PopupWindow` modal dialogs |
| `ZLayers.TOOLTIP` | `30_000` | Tooltips, drag-and-drop ghosts |

Every `Draw(..., int z)` call writes at `_current.ZIndex + z`. Elements that expose a `Bindable<ZIndex?>` property use `ZIndex.Absolute(int)` or `ZIndex.Relative(int)` via `zIndex.GetValue(parentZ)` to choose either a fixed layer or a relative offset.

---

## 8. Backdrop Dimming (`Dim` & `PopupBackdropEffect`)

`RenderContext.Dim(...)` applies a non-destructive visual scrim to the underlying canvas—commonly used by `Popup` before rendering a modal dialog:

```csharp
context.Dim(
    area: null,                          // null = full canvas (subject to active clip)
    factor: 0.35f,                       // 0.0 = scrimColor, 1.0 = unaltered
    scrimColor: NKColor.FromRgb(10, 12, 18),
    effect: PopupBackdropEffect.DIM,     // DIM, FAINT, DITHER, SOLID, NONE
    ditherChar: '░',
    dimPaletteAsRgb: true
);
```

- **`DIM`**: Blends underlying foreground/background colors toward `scrimColor` by `factor` and applies `NKTextStyles.FAINT` while keeping existing characters intact.
- **`FAINT`**: Applies `NKTextStyles.FAINT` without altering color formats.
- **`DITHER`**: Applies a half-tone pattern using `ditherChar`.
- **`SOLID`**: Fills the region with `ditherChar` and `scrimColor`.
- **`NONE`**: No-op.

---

## 9. Spatial Hit-Testing (`HitMap`, `HitTarget`, `HitTestBehavior`)

`RenderContext.RegisterHitTarget(...)` connects rendering to mouse input without needing a separate hit-test pass:

1. **Staging / Atomic Commit**: At the start of a frame (`NKAppView.Render()`), `HitMap.Clear()` switches `HitMap` into staging mode while preserving the previous frame's active targets for concurrent mouse queries. Once rendering completes, `HitMap.Commit()` atomically promotes `_staging` to `_targets`.
2. **Clipped Bounds Registration**: `RegisterHitTarget` converts `localBounds` via `_current.Origin`, intersects with `GetEffectiveClip()`, skips empty/zero-area or `HitTestBehavior.NONE` targets, assigns `ZIndex = _current.ZIndex` and `PaintOrder = HitMap.NextPaintOrder()`, and adds a `HitTarget`.
3. **Hit Resolution (`HitMap.HitTest(Point2D)`)**:
   - Finds all targets whose `GlobalBounds` contain `screenPoint` (excluding `HitTestBehavior.NONE`).
   - Sorts candidates topmost-first: **highest `ZIndex`**, then **highest `PaintOrder`** (Painter's Algorithm).
   - Iterates downward, collecting matching targets and **stopping immediately after the first `HitTestBehavior.OPAQUE` target** (`HitTestBehavior.TRANSLUCENT` receives the hit while letting underlying targets receive it too).
4. **Event Delivery (`ElementMouseEventArgs`)**: `ElementsMouseDispatcher` computes `LocalPosition = screenPoint - target.LocalOrigin`, manages hover (`IsHovered`, `OnMouseEnter`, `OnMouseLeave`), press/click (`IsPressed`, `OnMouseDown`, `OnMouseUp`, `OnClick`), move, and scroll callbacks, and halts bubbling when `args.Handled = true`.

---

## 10. Complete Example: Clipped Hyperlink Card with Hover Hit Target

```csharp
using Metriks;
using NeoKolors.Common;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;

public sealed class LinkCardElement : IElement {
    public string Title { get; init; }
    public string Url   { get; init; }
    public Bindable<bool> IsHovered { get; } = new Signal<bool>(false);
    public Action<ElementMouseEventArgs>? OnClick { get; init; }

    public LinkCardElement(string title, string url, Action<ElementMouseEventArgs>? onClick = null) {
        Title   = title;
        Url     = url;
        OnClick = onClick;
    }

    public Size2D Measure(LayoutContext context) => new(Math.Max(20, Title.Length + 4), 3);

    public void Render(RenderContext context, Size2D parent) {
        var bounds = new Rect2D(0, 0, Math.Min(parent.X, Math.Max(20, Title.Length + 4)), Math.Min(parent.Y, 3));
        var bg     = IsHovered.Get() ? NKColor.FromRgb(40, 60, 100) : NKColor.FromRgb(24, 28, 40);
        var style  = new NKStyle(NKColor.Cyan, bg, NKTextStyles.BOLD | NKTextStyles.UNDERLINE);

        using (context.PushScope(clip: bounds, style: style, linkUrl: Url)) {
            context.DrawRect(new AnsiChar(' ', style), 0, 0, bounds.HigherX, bounds.HigherY, z: 0);
            NKBorderStyle.GetRounded(NKColor.Cyan).Draw(bounds, context, z: 1);
            context.Draw(new AnsiString(Title, style), 2, 1, z: 2);

            context.RegisterHitTarget(
                element: this,
                localBounds: bounds,
                behavior: HitTestBehavior.OPAQUE,
                onClick: OnClick,
                isHovered: IsHovered
            );
        }
    }
}
```
