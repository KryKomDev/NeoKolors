# NeoKolors TUI Styling, Borders & Coloring System

In NeoKolors, styling is composed from compact value structs (`NKStyle`, `NKColor`, `Sizing`,
`Spacing`, `Dimension`), border/table renderers (`NKBorderStyle`, `NKTableStyle`), and coloring
strategies (`IColoringStrategy`).

---

## 1. Text & Cell Styling (`NKStyle` & `NKColor`)

Elements like `Text`, `Button`, `TextInput`, and `PopupWindow` accept `NKStyle` and `NKColor`
directly or through dedicated style records (`TextInputStyle`, `NumberInputStyle`, `SliderStyle`,
`SelectionListStyle`):

```csharp
using NeoKolors.Common;
using NeoKolors.Tui.Elements;

var button = Button.FromText(
    " Save ",
    normalStyle: new NKStyle(NKColor.White, NKColor.FromRgb(40, 80, 160), NKTextStyles.BOLD),
    hoverStyle:  new NKStyle(NKColor.Black, NKColor.Cyan, NKTextStyles.BOLD),
    pressStyle:  new NKStyle(NKColor.White, NKColor.DarkBlue, NKTextStyles.BOLD)
);
```

When rendering via `RenderContext`, `context.PushStyle(...)`, `PushForeground(...)`, and
`PushBackground(...)` cascade styles onto child drawing calls using `NKStyle`'s `<<` inheritance
operator.

---

## 2. Layout Geometry (`Dimension`, `Sizing`, `Spacing`)

- **`Dimension`**: Discriminated union (`Fixed`, `Grow`, `Fit`) with factory helpers:
    - `Dimension.Chars(n)` / implicit `int`
    - `Dimension.Percent(p)` (relative to parent)
    - `Dimension.Vw(p)` / `Dimension.Vh(p)` (relative to viewport)
    - `Dimension.Fr(weight)` / `Dimension.Auto` (proportional track growth)
    - `Dimension.FitContent(min, max)` (intrinsic content fit)
- **`Sizing`**: Combines `Width` and `Height` `Dimension` values (`Sizing.Auto`,
  `Sizing.FitContent`,
  `Sizing.Fixed(w, h)`).
- **`Spacing`**: Four-sided `Top`, `Bottom`, `Left`, `Right` dimensions for `Margin` and `Padding`.

---

## 3. Border & Table Styles (`NKBorderStyle`, `NKTableStyle`)

`NKBorderStyle` and `NKTableStyle` offer rich built-in factory presets with optional color/style
arguments:

- `GetAscii`, `GetNormal`, `GetRounded`, `GetThick`, `GetDouble`, `GetSolid`, `GetBorderless`
- `GetInset`, `GetOutset`, `GetInsetThick`, `GetOutsetThick`
- `NKTableStyle` also provides `GetDoubleHeader` and `GetMinimal`, plus `Features` flags.

---

## 4. Gradient & Solid Coloring (`IColoringStrategy`)

Used by typography and visual renderers to shade text or surfaces dynamically across bounding boxes:

- `SolidColor(NKColor color)`
- `HorizontalGradient(params NKColor[] colors)` (with optional `float tilt`)
- `VerticalGradient(params NKColor[] colors)` (with optional `float tilt`)
- `ColoringStrategies` helper presets.
