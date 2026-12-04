# NeoKolors.Tui.Lifecycle.Inline

`NeoKolors.Tui.Lifecycle.Inline` provides inline terminal lifecycle management
(`InlineLifecycleHost`
and `InlineContext`) for rendering live-updating `IElement` trees directly inside standard console
scrollback via `NKInlineScreen`—without switching to a full-screen alternate buffer.

---

## Core Components

### `InlineLifecycleHost`

Inherits `LifecycleController` and manages:

- `TargetFps` (default `20`): Frame rate for inline redraws and `Tick` events.
- `AutoHideCursor` (default `true`): Hides the hardware cursor while live output runs and restores
  it on exit.
- `DisableAutoWrap` (default `true`): Prevents line wrapping artifacts on narrow terminals.
- `PersistOnExit` (default `true`): Keeps the final rendered frame in terminal scrollback when
  `true`, or clears it cleanly when `false`.
- `Tick` (`event Action<TimeSpan>?`): Fired each frame before rendering (ideal for driving
  `ITickableElement` animations).
- `RunAsync(IElement root, Func<InlineContext, Task> action, CancellationToken)` / `Run(...)`.

### `InlineContext`

Passed to the workload delegate inside `RunAsync` / `Run`:

- `ElapsedTime`: Total elapsed time since the inline session started.
- `PersistOnExit`: Can be toggled dynamically before exiting.
- `Invalidate()` / `RequestExit()`: Request an immediate redraw or exit the loop early.

---

## Usage Example

```csharp
using NeoKolors.Tui.Elements;
using NeoKolors.Tui.Lifecycle.Inline;

var spinner = new SpinnerElement(SpinnerStyle.Dots);
var host    = new InlineLifecycleHost { TargetFps = 20, PersistOnExit = true };

host.Tick += delta => spinner.Tick(delta);

await host.RunAsync(spinner, async ctx => {
    await Task.Delay(2000);
    ctx.RequestExit();
});
```

For higher-level status spinners and progress bars built on top of `InlineLifecycleHost`, see
[NeoKolors.Tui.Widgets](../../Widgets/README.md).
