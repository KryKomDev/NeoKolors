# Tutorial: 2D Terminal Game Development (`NeoKolors.Tui.Lifecycle.Game2D`)

In this tutorial, you will learn how to build a real-time 2D terminal game using `Game2DLoop`, decouple 60 Hz deterministic physics from variable frame rates using `FixedTimestepAccumulator`, cull entities with `Camera2D`, organize rendering into ordered layers via `Render2DPipeline`, and manage screens using `Game2DSceneStack`.

---

## 1. Prerequisites

```bash
dotnet new console -n Game2DTutorial
cd Game2DTutorial
dotnet add package NeoKolors.Common
dotnet add package NeoKolors.Console
dotnet add package NeoKolors.Tui.Core
dotnet add package NeoKolors.Tui.Lifecycle.Core
dotnet add package NeoKolors.Tui.Lifecycle.Game2D
```

---

## 2. Setting Up `Game2DLoop`, `Camera2D`, and `NKCharScreen`

```csharp
using System.Text;
using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Lifecycle.Game2D;

Console.OutputEncoding = Encoding.UTF8;

var screenSize = new Size2D(80, 24);
var screen     = new NKCharScreen(screenSize);

var game = new Game2DLoop {
    TargetFps = 60
};

// Configure deterministic 60 Hz simulation step
game.Accumulator.TargetStep = TimeSpan.FromSeconds(1.0 / 60.0);
game.Accumulator.MaxAccumulatedDelta = TimeSpan.FromSeconds(0.25);

// Configure camera viewport in world/terminal cells
game.Camera.ViewportWidth  = screenSize.X;
game.Camera.ViewportHeight = screenSize.Y;
game.Camera.X = screenSize.X / 2f;
game.Camera.Y = screenSize.Y / 2f;
```

---

## 3. Creating Ordered `IRender2DStage` Passes

`Render2DPipeline` executes stages ordered by `Render2DLayer` (`BACKGROUND`, `WORLD`, `ENTITIES`, `PARTICLES`, `FOREGROUND`, `UI`) and `OrderWithinLayer`.

```csharp
public sealed class WorldState {
    public float PlayerX = 40f;
    public float PlayerY = 12f;
    public float PrevX   = 40f;
    public float PrevY   = 12f;
    public float VelX    = 18f;
}

public sealed class ActorRenderStage : IRender2DStage {
    private readonly NKCharScreen _screen;
    private readonly WorldState _state;

    public string Name => "ActorRender";
    public Render2DLayer Layer => Render2DLayer.ENTITIES;
    public int OrderWithinLayer => 0;
    public bool IsEnabled { get; set; } = true;

    public ActorRenderStage(NKCharScreen screen, WorldState state) {
        _screen = screen;
        _state  = state;
    }

    public void Render(Game2DRenderContext ctx) {
        _screen.Clean();

        // Smooth inter-frame interpolation using ctx.Alpha
        float interpX = _state.PrevX + (_state.PlayerX - _state.PrevX) * (float)ctx.Alpha;
        float interpY = _state.PrevY + (_state.PlayerY - _state.PrevY) * (float)ctx.Alpha;

        ctx.Camera.WorldToScreen(interpX, interpY, out float sx, out float sy);
        int px = (int)MathF.Round(sx);
        int py = (int)MathF.Round(sy);

        if (px >= 0 && px < _screen.Width && py >= 0 && py < _screen.Height) {
            _screen.Draw(new AnsiChar('@', new NKStyle(NKColor.Cyan, styles: NKTextStyles.BOLD)), px, py, 0);
        }

        _screen.Draw(new AnsiString($"Time: {ctx.Time.TotalTime.TotalSeconds:F1}s", new NKStyle(NKColor.Yellow)), 1, 0, 0);
        _screen.Render();
    }
}
```

---

## 4. Wiring Simulation, Input, and Running the Loop

```csharp
var state = new WorldState();
game.UserState = state;
game.Pipeline.AddStage(new ActorRenderStage(screen, state));

game.FixedUpdating += ctx => {
    state.PrevX = state.PlayerX;
    state.PrevY = state.PlayerY;

    state.PlayerX += state.VelX * ctx.FixedDeltaSecondsF;
    if (state.PlayerX <= 1 || state.PlayerX >= screen.Width - 2)
        state.VelX = -state.VelX;
};

NKConsole.Key += k => {
    if (k.Down && (k.Key == KeyCode.ESCAPE || k.Char is 'q' or 'Q'))
        game.Stop();
};

try {
    NKConsole.HideCursor();
    NKConsole.EnableAltBuffer();
    NKConsole.StartInputInterception();
    game.Run();
}
finally {
    game.Stop();
    NKConsole.StopInputInterception();
    NKConsole.DisableAltBuffer();
    NKConsole.ShowCursor();
}
```

---

## 5. Multi-Scene Games with `Game2DSceneStack`

For games with a Title Menu, Gameplay Level, and Pause Screen, implement `IGame2DScene` and push/pop scenes via `game.SceneStack`:

- `OnEnter(Game2DUpdateContext)` / `OnExit(Game2DUpdateContext)`
- `FixedUpdate(Game2DFixedContext)`
- `Update(Game2DUpdateContext)`
- `Render(Game2DRenderContext)`

See [`Examples/ExampleGame2D.cs`](https://github.com/KryKomDev/NeoKolors/blob/main/Examples/ExampleGame2D.cs) (*Cosmic Defender 2D*) for a complete multi-stage arcade game.

---

## Next Steps

- [2D Game Loop Engine](../../../Src/Tui/Lifecycle/Game2D/README.md)
- [Core Lifecycle & FrameClock](../../../Src/Tui/Lifecycle/Core/README.md)
- [Tutorial 10: Custom Fonts & Typography](../../../Src/Tui/Docs/Fonts/Tutorial-Custom-Fonts.md)
