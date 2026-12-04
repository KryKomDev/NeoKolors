# Tutorial: Inline Widgets & Live Console UI (`NeoKolors.Tui.Widgets` & `Inline`)

Unlike full-screen TUI applications that switch to an alternate terminal buffer, `NeoKolors.Tui.Widgets` and `NeoKolors.Tui.Lifecycle.Inline` render animated spinners, progress bars, tables, and custom element trees directly inline in the standard terminal scrollback.

---

## 1. Prerequisites

```bash
dotnet new console -n InlineWidgetsTutorial
cd InlineWidgetsTutorial
dotnet add package NeoKolors.Tui.Widgets
```

```csharp
using System.Text;
using NeoKolors.Common;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;
using NeoKolors.Tui.Lifecycle.Inline;
using NeoKolors.Tui.Widgets;

Console.OutputEncoding = Encoding.UTF8;
```

---

## 2. Animated Status Spinners (`NKWidgets.StatusAsync`)

```csharp
await NKWidgets.StatusAsync(
    initialText: "Connecting to cluster...",
    action: async ctx => {
        await Task.Delay(700);
        ctx.Status = "Downloading manifest...";
        await Task.Delay(700);
        ctx.Success("Cluster synchronized!");
    },
    spinnerStyle: SpinnerStyle.Dots
);
```

To indicate failure instead, call `ctx.Fail("Connection refused")`.

---

## 3. Smooth Progress Bars (`NKWidgets.ProgressAsync`)

`ProgressBarElement` uses Unicode sub-cell fractional block characters for smooth progress animation:

```csharp
await NKWidgets.ProgressAsync(
    title: "Installing dependencies...",
    action: async ctx => {
        for (int i = 0; i <= 100; i += 2) {
            ctx.Report(i / 100.0, $"Installing dependencies ({i}%)...");
            await Task.Delay(30);
        }
    }
);
```

---

## 4. Custom Live Element Trees (`NKWidgets.LiveAsync`)

You can render *any* `NeoKolors.Tui.Elements` tree (including `Flex`, `Border`, `Table`, `SpinnerElement`, `ProgressBarElement`, and reactive `Signal<T>`) inline with `NKWidgets.LiveAsync`:

```csharp
var stepName = new Signal<string>("Initializing");
var spinner  = new SpinnerElement(SpinnerStyle.Arc);

var card = new Border(
    element: new Flex(
        children: new IElement[] {
            spinner,
            new Text((Func<AnsiString>)(() => new AnsiString($"Worker: {stepName.Value}", new NKStyle(NKColor.Cyan))))
        },
        direction: FlexDirection.ROW,
        gap: 1
    ),
    style: NKBorderStyle.GetRounded(NKColor.Cyan),
    padding: new Spacing(Dimension.Chars(0), Dimension.Chars(1))
);

await NKWidgets.LiveAsync(
    root: card,
    action: async ctx => {
        await Task.Delay(800);
        stepName.Value = "Compiling shaders";
        ctx.Invalidate();
        await Task.Delay(800);
        stepName.Value = "Done";
        ctx.Invalidate();
    },
    fps: 20,
    persistOnExit: true
);
```

---

## 5. Static One-Shot Element Rendering (`NKWidgets.Render`)

To print a `Table`, `Border`, or `Flex` once directly into standard output without starting an animation loop, use `NKWidgets.Render`:

```csharp
var summaryTable = Table.FromText(
    headers: new[] { "Service", "Latency" },
    rows: new[] { new[] { "Auth", "12ms" }, new[] { "Storage", "8ms" } },
    style: NKTableStyle.GetRounded()
);

NKWidgets.Render(summaryTable);
```

---

## 6. Low-Level `InlineLifecycleHost` and `NKInlineScreen`

`NKWidgets` is built on `NeoKolors.Tui.Lifecycle.Inline`. Use `InlineLifecycleHost` directly when you want fine-grained control over `Tick` events, `AutoHideCursor`, `DisableAutoWrap`, or custom `IInlineScreen` sizing:

```csharp
var host = new InlineLifecycleHost {
    TargetFps = 30,
    AutoHideCursor = true,
    PersistOnExit = true
};

host.Tick += delta => {
    spinner.Tick(delta);
};

await host.RunAsync(card, async ctx => {
    await Task.Delay(1500);
    ctx.RequestExit();
});
```

---

## Next Steps

- [Widgets Suite](../../../Src/Tui/Widgets/README.md)
- [Inline Lifecycle Host](../../../Src/Tui/Lifecycle/Inline/README.md)
- [Tutorial 9: 2D Terminal Game Development](08-Game2D-Development.md)
