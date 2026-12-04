# NeoKolors.Tui.Lifecycle.Game2D

[![Build & Test](https://img.shields.io/github/actions/workflow/status/KryKomDev/NeoKolors/ci.yml?branch=main&style=for-the-badge&label=Build%20%26%20Test&labelColor=%232a313c)](https://github.com/KryKomDev/NeoKolors/actions/workflows/ci.yml) [![NuGet Version](https://img.shields.io/nuget/v/NeoKolors.Tui.Lifecycle.Game2D?style=for-the-badge&labelColor=%232a313c&color=%23e051c6)](https://www.nuget.org/packages/NeoKolors.Tui.Lifecycle.Game2D) [![NuGet Downloads](https://img.shields.io/nuget/dt/NeoKolors.Tui.Lifecycle.Game2D?style=for-the-badge&labelColor=%232a313c&color=%23d69a00)](https://www.nuget.org/packages/NeoKolors.Tui.Lifecycle.Game2D) [![License](https://img.shields.io/github/license/KryKomDev/NeoKolors?style=for-the-badge&labelColor=%232a313c&color=%2358a6ff)](https://github.com/KryKomDev/NeoKolors/blob/main/LICENSE)

`NeoKolors.Tui.Lifecycle.Game2D` is a dedicated 2D terminal game engine providing fixed-timestep
game loops, 2D camera viewport transformations, scene management, and modular multi-stage rendering
pipelines.

---

## Architecture

```
                       ┌─────────────────────────┐
                       │       Game2DLoop        │
                       └────────────┬────────────┘
                                    │
            ┌───────────────────────┴────────────────────────┐
            ▼                                                ▼
┌────────────────────────┐                       ┌───────────────────────┐
│ FixedTimestep Tick     │                       │ Variable Render Tick  │
│  - FixedUpdating       │                       │  - Render2DPipeline   │
│  - Accumulator.Target  │                       │  - Camera2D transform │
└────────────────────────┘                       └───────────┬───────────┘
                                                             │
                              ┌──────────────────────────────┼──────────────────────────────┐
                              ▼                              ▼                              ▼
                     ┌──────────────────┐           ┌──────────────────┐           ┌──────────────────┐
                     │ Background Stage │           │  Entities Stage  │           │    HUD Stage     │
                     └──────────────────┘           └──────────────────┘           └──────────────────┘
```

---

## Core Components

### 1. Game Loop (`Game2DLoop`)

`Game2DLoop` drives game execution, decoupling fixed physics ticks from variable render frames:

- `TargetFps`: Target render framerate (default `60`, `-1` for unlimited).
- `Accumulator`: `FixedTimestepAccumulator` controlling `TargetStep` (default 60 Hz).
- `Camera`: Built-in `Camera2D` viewport.
- `Pipeline`: Built-in `Render2DPipeline`.
- `SceneStack`: Built-in `Game2DSceneStack`.
- Events: `InputPolling`, `FixedUpdating`, `Updating`, `Rendering`.

```csharp
using Metriks;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Lifecycle.Game2D;

var screen = new NKCharScreen(new Size2D(120, 35));

var loop = new Game2DLoop {
    TargetFps = 60
};

loop.Accumulator.TargetStep = TimeSpan.FromSeconds(1.0 / 60.0);
loop.Camera.ViewportWidth   = screen.Width;
loop.Camera.ViewportHeight  = screen.Height;

loop.FixedUpdating += ctx => {
    // 60 Hz physics update
    player.Update(ctx.FixedDeltaSecondsF);
};

loop.Run();
```

---

### 2. 2D Camera (`Camera2D`)

Translates world coordinates to terminal character screen cells, supporting viewport sizing,
zooming, and AABB visibility culling:

```csharp
using NeoKolors.Tui.Lifecycle.Game2D;

var camera = new Camera2D {
    ViewportWidth  = 80,
    ViewportHeight = 24,
    X = playerX,
    Y = playerY,
    Zoom = 1.0f
};

camera.WorldToScreen(enemyX, enemyY, out float screenX, out float screenY);
```

---

### 3. Modular Rendering Pipeline (`Render2DPipeline` & `IRender2DStage`)

Render passes are organized into ordered layers (`Render2DLayer`: `BACKGROUND`, `WORLD`,
`ENTITIES`, `PARTICLES`, `FOREGROUND`, `UI`):

```csharp
public class WorldEntitiesStage(NKCharScreen screen, GameState state) : IRender2DStage {
    public string Name => "WorldEntities";
    public Render2DLayer Layer => Render2DLayer.ENTITIES;
    public int OrderWithinLayer => 0;
    public bool IsEnabled { get; set; } = true;

    public void Render(Game2DRenderContext context) {
        foreach (var entity in state.Entities) {
            if (!context.Camera.IsAabbVisible(entity.X, entity.Y, 1, 1))
                continue;

            context.Camera.WorldToScreen(entity.X, entity.Y, out float sx, out float sy);
            screen.Draw(entity.Glyph, (int)sx, (int)sy, z: 0);
        }
    }
}

loop.Pipeline.AddStage(new WorldEntitiesStage(screen, gameState));
```

---

## Complete Game Example

Check out [
`Examples/ExampleGame2D.cs`](https://github.com/KryKomDev/NeoKolors/blob/main/Examples/ExampleGame2D.cs)
for *Cosmic Defender 2D*, a complete, playable 2D arcade terminal game built with this engine.
