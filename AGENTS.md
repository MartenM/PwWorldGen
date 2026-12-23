# Agent notes

PixelWalker bot (.NET 10, PixelPilot) that generates seeded cave worlds and runs a cave game on them. See `README.md` for the overview.

## Coordinates
- Origin (0,0) is the top-left of the world.
- X increases to the right, **Y increases downward**. "Higher" terrain means a *smaller* Y.
- `context.TerrainHeight[x]` is the Y of the surface in column x; underground is `y > TerrainHeight[x]`.

## Generation
- Steps implement `IWorldGeneratorStep` (usually via `WorldGeneratorStepBase`) and are registered in order in `WorldGeneratorService`. Order matters: later steps overwrite earlier ones.
- Write blocks through `WorldContext.PlaceBlock` (bounds-checked). Layers are `WorldLayer.Foreground`, `Background`, `Overlay`.
- Keep generation deterministic per seed: use `context.Rnd`, `context.CreateNoise()`, or a `Random` derived from `context.Seed`. Never use an unseeded `Random`.
- Tunables belong in `WorldGeneratorOptions`; presets are in `CaveGame/WorldPresets.cs`.
- Prefab JSON in `Data/` must be set to copy to the output directory in the `.csproj`.

## Building
- `dotnet build` from the repo root. Running needs real bot credentials in `appsettings.local.json`, so you usually can't run it; just make sure it builds.
- The SQLite schema uses EF Core migrations (`Migrations/`); add a migration when changing `Domain/Models`.
