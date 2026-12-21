# PwWorldGen

![PwWorldGen example world](misc/readme-banner-example.png)

A procedural world generator bot for PixelWalker, built on [PixelPilot](https://www.nuget.org/packages/PixelPilot.Core). It generates seeded cave worlds in-game and runs a cave game on top of them, with progress tracked in SQLite.

## Running

1. Put bot credentials (`Email`, `Password`) in `src/PwWorldGen.App/appsettings.local.json`.
2. `dotnet run --project src/PwWorldGen.App`

Requires .NET 10.

## Generation

`WorldGeneratorService` builds a world from a seed by running these steps in order on a shared `WorldContext`:

1. **Terrain**: base ground, stone patches, ore veins
2. **Underground**: caves, big caverns, water bodies, liquid pools
3. **Surface**: foliage, huge trees, clouds
4. **Dungeons**: jungle temple, vines dungeon (assembled from prefab parts in `Data/Dungeons`)
5. **Structures**: world spawn, treasure

Tuning (ground height, ore/pool/tree density, cavern size, lighting, etc.) is in `WorldGeneratorOptions`. New steps implement `IWorldGeneratorStep` and get registered in `WorldGeneratorService`.
