# Tutorial: TUI Layouts, Styling & Custom Elements

In this tutorial, you will learn how to compose responsive layouts with `Flex`, `Grid`, `Table`, `List`, `Border`, and `ScrollViewer`, size elements with `Dimension`, `Sizing`, and `Spacing`, apply border/table styles and gradients (`NKBorderStyle`, `NKTableStyle`, `IColoringStrategy`), and write a custom `IElement` using `RenderContext` and `RenderScope`.

---

## 1. Prerequisites

```bash
dotnet add package NeoKolors.Tui
```

All layout primitives live in `NeoKolors.Tui.Core` and UI elements live in `NeoKolors.Tui.Elements`.

---

## 2. Sizing & Spacing with `Dimension`, `Sizing`, and `Spacing`

NeoKolors measures layout geometry in terminal character cells using `Dimension`:

| Helper | Meaning |
| :--- | :--- |
| `Dimension.Chars(20)` | Fixed 20 character cells (also implicit from `int`) |
| `Dimension.Percent(50)` | 50% of the parent dimension |
| `Dimension.Vw(80)` / `Dimension.Vh(50)` | 80% of viewport width / 50% of viewport height |
| `Dimension.Fr(2)` | Fractional grow track (`2fr` in `Grid` or `Flex`) |
| `Dimension.FitContent()` | Shrink-wraps to intrinsic content size |
| `Dimension.Auto` | Grows proportionally (`Grow(1)`) |

```csharp
using NeoKolors.Tui.Core;

var panelSizing = new Sizing(
    width: Dimension.Percent(60),
    height: Dimension.Chars(12)
);

// Top/Bottom = 1 row, Left/Right = 2 columns
var cardPadding = new Spacing(vertical: Dimension.Chars(1), horizontal: Dimension.Chars(2));
```

---

## 3. Flexbox Layouts (`Flex` & `FlexItem`)

Use `Flex.Row(...)` and `Flex.Column(...)` or the `Flex` constructor with `FlexDirection`, `JustifyContent`, `FlexAlign`, and `Gap`:

```csharp
using NeoKolors.Common;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;

var header = new Flex(
    children: new IElement[] {
        new Text(AnsiString.Parse("{:b}{:f#cyan}NeoKolors Dashboard")),
        Flex.Item(new Text("v2026"), alignSelf: FlexAlign.END)
    },
    direction: FlexDirection.ROW,
    justifyContent: JustifyContent.SPACE_BETWEEN,
    alignItems: FlexAlign.CENTER
);

// Use Flex.Item(child, grow: 1) to let a panel consume remaining space
var body = Flex.Row(
    Flex.Item(new Border(new Text("Sidebar")), basis: Dimension.Chars(24)),
    Flex.Item(new Border(new Text("Main Workspace")), grow: 1)
);
```

---

## 4. Tabular Layouts (`Grid` & `GridCell`)

`Grid` arranges children across explicit `Columns` and `Rows` tracks with `RowGap` and `ColumnGap`:

```csharp
var dashboardGrid = new Grid(
    columns: new[] { Dimension.Chars(25), Dimension.Fr(1), Dimension.Fr(2) },
    rows: new[] { Dimension.Chars(3), Dimension.Fr(1), Dimension.Chars(1) },
    children: new[] {
        Grid.Cell(new Border(new Text("Top Banner")), row: 0, column: 0, columnSpan: 3),
        Grid.Cell(new Border(new Text("Nav")),        row: 1, column: 0),
        Grid.Cell(new Border(new Text("Details")),    row: 1, column: 1, columnSpan: 2),
        Grid.Cell(new Text("Ready"),                  row: 2, column: 0, columnSpan: 3)
    }
);
```

---

## 5. Tables, Lists & Scrollable Viewports

### `Table` with `NKTableStyle`

```csharp
var headers = new[] { "Package", "Role", "Status" };
var rows = new List<IReadOnlyList<string>> {
    new[] { "Common",   "Colors & ANSI",  "Stable" },
    new[] { "Elements", "UI Components",  "Stable" },
    new[] { "Widgets",  "Inline CLI UI",  "Stable" }
};

var table = Table.FromText(
    headers: headers,
    rows: rows,
    style: NKTableStyle.GetRounded(NKColor.Cyan)
);
```

### `List` with `ListPoints`

```csharp
var checklist = new List(
    items: new IElement[] {
        new Text("Configure drivers"),
        new Text("Build layout tree"),
        new Text("Render screen diff")
    },
    pointGenerator: ListPoints.NumberDot,
    pointStyle: new NKStyle(NKColor.Yellow),
    pointGap: 1
);
```

### `ScrollViewer`

Wrap tall content in `ScrollViewer` for clipped scrolling and automatic scrollbars:

```csharp
var scroller = new ScrollViewer(checklist)
    .WithVerticalScroll(ScrollBarVisibility.AUTO)
    .WithSizing(new Sizing(Dimension.Chars(40), Dimension.Chars(8)));
```

---

## 6. Styling Borders & Gradient Text (`NKBorderStyle` & `IColoringStrategy`)

```csharp
// Borders with custom styles and coloring
var gradientBorder = new Border(
    element: new Text("Gradient Frame"),
    style: NKBorderStyle.GetDouble(NKColor.Magenta),
    padding: new Spacing(Dimension.Chars(1), Dimension.Chars(2)),
    background: NKColor.FromRgb(18, 20, 30)
);

// Coloring strategies for fonts/banners
IColoringStrategy gradient = new HorizontalGradient(
    NKColor.FromRgb(0, 220, 255),
    NKColor.FromRgb(180, 90, 255)
);
```

---

## 7. Authoring a Custom `IElement` with `RenderContext`

To create your own UI component, implement `IElement` (`Measure(LayoutContext)` and `Render(RenderContext, Size2D)`). Use `using (context.PushScope(...))` so origin, clip, style, and z-index automatically restore when your element finishes drawing.

```csharp
using Metriks;
using NeoKolors.Common;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;

public sealed class BadgeElement : IElement {
    public string Label { get; init; }
    public NKStyle Style { get; init; }

    public BadgeElement(string label, NKStyle? style = null) {
        Label = label;
        Style = style ?? new NKStyle(NKColor.Black, NKColor.Cyan, NKTextStyles.BOLD);
    }

    public Size2D Measure(LayoutContext context) {
        return new Size2D(Label.Length + 2, 1);
    }

    public void Render(RenderContext context, Size2D parent) {
        var bounds = new Rect2D(0, 0, Math.Min(parent.X, Label.Length + 2), 1);

        using (context.PushScope(clip: bounds, style: Style)) {
            context.Draw(new AnsiString($" {Label} ", Style), 0, 0, 0);
        }
    }
}
```

---

## Next Steps

- [Core Canvas, Screen & RenderContext](../../../Src/Tui/Docs/Core/Canvas-and-Screen.md)
- [RenderContext & Related Structures](../../../Src/Tui/Docs/Core/RenderContext-and-Rendering.md)
- [Styling, Borders & Coloring](../../../Src/Tui/Docs/Styles/Styling-System.md)
- [Elements Suite](../../../Src/Tui/Elements/README.md)
- [Tutorial 7: TUI Forms, Keyboard Focus & Popups](06-Tui-Forms-Focus-and-Popups.md)
