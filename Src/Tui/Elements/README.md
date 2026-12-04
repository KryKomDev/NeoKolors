# NeoKolors.Tui.Elements

[![Build & Test](https://img.shields.io/github/actions/workflow/status/KryKomDev/NeoKolors/ci.yml?branch=main&style=for-the-badge&label=Build%20%26%20Test&labelColor=%232a313c)](https://github.com/KryKomDev/NeoKolors/actions/workflows/ci.yml) [![NuGet Version](https://img.shields.io/nuget/v/NeoKolors.Tui.Elements?style=for-the-badge&labelColor=%232a313c&color=%23e051c6)](https://www.nuget.org/packages/NeoKolors.Tui.Elements) [![NuGet Downloads](https://img.shields.io/nuget/dt/NeoKolors.Tui.Elements?style=for-the-badge&labelColor=%232a313c&color=%23d69a00)](https://www.nuget.org/packages/NeoKolors.Tui.Elements) [![License](https://img.shields.io/github/license/KryKomDev/NeoKolors?style=for-the-badge&labelColor=%232a313c&color=%2358a6ff)](https://github.com/KryKomDev/NeoKolors/blob/main/LICENSE)

`NeoKolors.Tui.Elements` provides the declarative UI component tree for the NeoKolors TUI framework,
including flexbox/grid layout containers, bordered frames, data tables, interactive form controls,
focus management, modal overlays, and live inline progress/spinner elements.

---

## Component Suite

### Layout & Framing

| Component                          | Description                                                                                                                                                     |
|:-----------------------------------|:----------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Flex` / `FlexBox` / `FlexItem`    | Flexbox layout container (`FlexDirection`, `JustifyContent`, `FlexAlign`, `Gap`, `Padding`, `Margin`, `Sizing`; `Flex.Row`, `Flex.Column`, `Flex.Item`).        |
| `Grid` / `GridCell`                | 2D track layout supporting `Dimension` columns/rows (`Chars`, `Percent`, `Fr`, `FitContent`), `RowGap`, `ColumnGap`, and `Grid.Cell(..., rowSpan, columnSpan)`. |
| `Border`                           | Box frame wrapping a child `IElement` with `IBorderStyle`, `Padding`, `Margin`, `Background`, and `Sizing`.                                                     |
| `ScrollViewer`                     | Scrollable viewport with configurable `ScrollBarVisibility`, `ScrollBarTheme`, wheel delta, and `ScrollTo` / `ScrollBy`.                                        |
| `Table`                            | Tabular grid with `Headers`, `Data` (`List2D<IElement>` or `Table.FromText`), `NKTableStyle`, column widths, and alignments.                                    |
| `List` / `ListItem` / `ListPoints` | Bullet, numbered, alphabetical, or Roman lists with customizable `ListPointGenerator`.                                                                          |
| `Text`                             | Styled text and typography element accepting `AnsiString`, `Func<AnsiString>`, `IAsciiFont`, `TextRenderingOptions`, and `NKAlign`.                             |

### Interactive Form & Selection Controls

| Component                            | Description                                                                                                                                               |
|:-------------------------------------|:----------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Button`                             | Focusable click button (`Button.FromText(...)` or custom content `IElement`) with `NormalStyle`, `HoverStyle`, `PressStyle`, `FocusStyle`, and `OnClick`. |
| `TextInput`                          | Focusable single-line input with placeholder, password masking (`IsPassword`), blinking cursor (`ITickableElement`), `OnTextChanged`, and `OnSubmit`.     |
| `NumberInput` / `NumberPicker`       | Validated numeric input with `Min`, `Max`, `Step`, `LargeStep`, `Prefix`/`Suffix`, and split/inline stepper styles.                                       |
| `Slider`                             | Horizontal or vertical range slider with `Min`, `Max`, `Step`, and keyboard/mouse scrubbing.                                                              |
| `SelectionList<T>` / `SelectionList` | Radio (`SelectionList.Radio`) and checkbox (`SelectionList.Checkbox`) lists with single/multiple selection modes.                                         |
| `SelectionGroup` / `SelectableItem`  | Composable keyboard-navigable group (`IFocusGroup`) wrapping arbitrary elements or `SelectableItem`s.                                                     |
| `Dropdown` / `DropdownButton`        | Popover dropdown menu anchored to a trigger button.                                                                                                       |

### Overlays, Live Feedback & Dispatchers

| Component                                                 | Description                                                                                                                                      |
|:----------------------------------------------------------|:-------------------------------------------------------------------------------------------------------------------------------------------------|
| `Popup` / `PopupWindow`                                   | Modal or non-modal overlay with `PopupPlacement`, backdrop dimming (`PopupBackdropEffect`), and `Alert` / `Confirm` / `Prompt` window factories. |
| `SpinnerElement` / `ProgressBarElement` / `StatusElement` | Animated spinners (`SpinnerStyle` presets), smooth fractional-block progress bars, and task status lines.                                        |
| `MouseRegion` / `ElementMouseExtensions`                  | Attaches `OnClick`, `OnHover`, `OnScroll`, etc. to any `IElement` (`element.OnClick(...)`).                                                      |
| `ElementsMouseDispatcher`                                 | Routes `NKConsole.Mouse` events via `HitMap` to hovered/clicked targets and optionally syncs focus to `KeyboardDispatcher`.                      |
| `ElementsKeyboardDispatcher` / `FocusScope`               | Manages `Tab` / `Shift+Tab`, directional focus, modal focus trapping (`TrapFocus`), and key delivery to `IFocusableElement`.                     |

---

## Core Usage

### 1. Flexbox & Grid Layout

```csharp
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;

var header = new Flex(
    children: new IElement[] { new Text("Left Item"), new Text("Right Item") },
    direction: FlexDirection.ROW,
    justifyContent: JustifyContent.SPACE_BETWEEN,
    alignItems: FlexAlign.CENTER,
    gap: 2
);

var grid = new Grid(
    columns: new[] { Dimension.Chars(20), Dimension.Fr(1) },
    rows: new[] { Dimension.Auto },
    children: new[] {
        Grid.Cell(new Text("Sidebar"), row: 0, column: 0),
        Grid.Cell(new Text("Main"),    row: 0, column: 1)
    }
);
```

### 2. Framed Containers & Buttons

```csharp
using NeoKolors.Common;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;

var btn = Button.FromText(
    " [ Submit Order ] ",
    onClick: _ => { /* handle click */ },
    normalStyle: new NKStyle(NKColor.White, NKColor.FromRgb(40, 80, 160), NKTextStyles.BOLD),
    hoverStyle: new NKStyle(NKColor.White, NKColor.FromRgb(60, 120, 240), NKTextStyles.BOLD)
);

var box = new Border(
    element: btn,
    style: NKBorderStyle.GetRounded(NKColor.FromRgb(0, 220, 180)),
    padding: new Spacing(Dimension.Chars(1), Dimension.Chars(2))
);
```

### 3. Tabular Data (`Table`)

```csharp
var table = Table.FromText(
    headers: new[] { "ID", "Process Name", "CPU %" },
    rows: new List<IReadOnlyList<string>> {
        new[] { "1042", "dotnet", "1.4%" },
        new[] { "2180", "terminal", "0.2%" }
    },
    style: NKTableStyle.GetRounded()
);
```

### 4. Mouse & Keyboard Dispatching

```csharp
var hitMap = new HitMap();
var keyboardDispatcher = new ElementsKeyboardDispatcher { RootElement = root };
var mouseDispatcher = new ElementsMouseDispatcher { KeyboardDispatcher = keyboardDispatcher };

NKConsole.Mouse += m => {
    mouseDispatcher.Dispatch(hitMap, m);
    view.Invalidate();
};

NKConsole.Key += k => {
    if (keyboardDispatcher.Dispatch(k))
        view.Invalidate();
};
```
