using System.Drawing;
using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;
using PixelPilot.Client.World.Zones;

namespace PwWorldGen.App.Services.Generator.Step;

/// <summary>
/// Freezes a few blob-shaped areas of the underground: rock turns to ice, cave floors get a snow cap,
/// water gets a frozen, slippery surface and the area gets its own cold zone (<see cref="ZoneName"/>).
/// Ores and minerals stay, so the ice still has something to dig for.
/// </summary>
public class IceCaveStep : IWorldGeneratorStep
{
    public const string ZoneName = "Ice Cave";

    private const int ZoneHue = 195;

    /// <summary>Rows kept clear below the deepest terrain point, so the ice does not reach the surface.</summary>
    private const int TopMargin = 10;

    /// <summary>Rows kept clear above the lava layer.</summary>
    private const int LavaMargin = 10;

    /// <summary>Open cells per torch, roughly.</summary>
    private const int CellsPerTorch = 260;

    /// <summary>Torches are kept at least this far apart.</summary>
    private const int TorchSpacing = 10;

    /// <summary>Chance that a free spot on a snowy floor grows an ice crystal.</summary>
    private const double CrystalChance = 0.06;

    /// <summary>How much the noise pushes the edge of an area in or out, as a part of its radius.</summary>
    private const double EdgeWobble = 0.35;

    private static readonly FlexBlock Empty = new(PixelBlock.Empty);
    private static readonly FlexBlock Snow = new(PixelBlock.WinterSnow);
    private static readonly FlexBlock FrozenWater = new(PixelBlock.WinterIceSlippery);
    private static readonly FlexBlock Torch = new(PixelBlock.DungeonTorchBlue);
    private static readonly FlexBlock[] Crystals = { new(PixelBlock.MineCrystalWhite), new(PixelBlock.MineCrystalCyan) };

    /// <summary>
    /// Ice from the edge of an area to its core: light ice at the edge, dark ice deep inside.
    /// </summary>
    private static readonly (FlexBlock Foreground, FlexBlock Background)[] IceLayers =
    {
        (new(PixelBlock.WinterIceLight), new(PixelBlock.WinterIceLightBg)),
        (new(PixelBlock.WinterIce), new(PixelBlock.WinterIceLightBg)),
        (new(PixelBlock.WinterIceDark), new(PixelBlock.WinterIceDarkBg)),
    };

    private static readonly (FlexBlock Foreground, FlexBlock Background) Glacier =
        (new(PixelBlock.WinterGlacier), new(PixelBlock.WinterGlacierBg));

    public string StepName => "Ice Caves";

    public void Apply(WorldContext context)
    {
        var top = context.TerrainHeight.Max() + TopMargin;
        var bottom = context.Height - Math.Max(0, context.Options.LavaLayerHeight) - LavaMargin;
        var minCount = Math.Max(0, context.Options.IceCaveMinCount);
        var maxCount = Math.Max(minCount, context.Options.IceCaveMaxCount);
        if (bottom - top < 20 || maxCount == 0)
        {
            return;
        }

        // Own random source, so adding ice caves does not change what the later steps make for a seed.
        var rnd = new Random(unchecked(context.Seed * 31 + 0x1CE5));
        var count = rnd.Next(minCount, maxCount + 1);

        var noise = context.CreateNoise();
        noise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        noise.SetFrequency(0.06f);

        var glacierNoise = context.CreateNoise();
        glacierNoise.SetNoiseType(FastNoiseLite.NoiseType.Perlin);
        glacierNoise.SetFrequency(0.12f);

        // Big caverns keep their own theme: ice stays out of their zones.
        var otherZones = context.Data.Zones
            .Where(z => z.Key.StartsWith(BigCavernStep.ZoneNamePrefix))
            .Select(z => z.Value)
            .ToList();

        var placed = new List<Rectangle>();
        for (int i = 0; i < count; i++)
        {
            if (!TryPickArea(context, rnd, top, bottom, placed, out var area)) continue;

            placed.Add(area);
            var zone = context.GetZone(ZoneName, ZoneHue);
            if (placed.Count == 1)
            {
                ConfigureZone(zone.Settings);
            }

            Freeze(context, rnd, noise, glacierNoise, area, zone, otherZones);
        }
    }

    /// <summary>
    /// Picks the bounding box of an ice area that keeps some distance from the ones placed already.
    /// </summary>
    private static bool TryPickArea(WorldContext context, Random rnd, int top, int bottom, List<Rectangle> placed, out Rectangle area)
    {
        var sizeModifier = Math.Max(0.1, context.Options.IceCaveSizeModifier);

        for (int attempt = 0; attempt < 20; attempt++)
        {
            var width = (int)(context.Width * (0.18 + rnd.NextDouble() * 0.12) * sizeModifier);
            width = Math.Clamp(width, 20, context.Width - 10);

            var height = (int)(width * (0.5 + rnd.NextDouble() * 0.3));
            height = Math.Clamp(height, 15, bottom - top);

            var x = rnd.Next(5, Math.Max(6, context.Width - width - 5));
            var y = rnd.Next(top, Math.Max(top + 1, bottom - height));

            var candidate = new Rectangle(x, y, width, height);
            if (placed.Any(p => p.IntersectsWith(Rectangle.Inflate(candidate, 8, 8))))
            {
                continue;
            }

            area = candidate;
            return true;
        }

        area = Rectangle.Empty;
        return false;
    }

    private static void Freeze(WorldContext context, Random rnd, FastNoiseLite noise, FastNoiseLite glacierNoise,
        Rectangle area, WorldZone zone, List<WorldZone> otherZones)
    {
        var underGround = context.GetZone(GenerateBaseStep.UnderGroundZoneName);
        var cx = area.X + area.Width / 2.0;
        var cy = area.Y + area.Height / 2.0;
        var rx = area.Width / 2.0;
        var ry = area.Height / 2.0;

        // How deep each frozen cell lies in the area: 0 at the edge, 1 in the middle. Negative = not frozen.
        var depth = new double[area.Width, area.Height];

        for (int lx = 0; lx < area.Width; lx++)
        {
            for (int ly = 0; ly < area.Height; ly++)
            {
                var x = area.X + lx;
                var y = area.Y + ly;
                depth[lx, ly] = -1;
                if (x < 0 || x >= context.Width || y < 0 || y >= context.Height) continue;
                if (otherZones.Any(z => z.Contains(x, y))) continue;

                var dx = (x - cx) / rx;
                var dy = (y - cy) / ry;
                var d = Math.Sqrt(dx * dx + dy * dy) + noise.GetNoise(x, y) * EdgeWobble;
                if (d >= 1) continue;

                depth[lx, ly] = 1 - d;
                zone.Add(x, y);
                underGround.Remove(x, y);

                FreezeCell(context, glacierNoise, x, y, 1 - d);
            }
        }

        // Second pass, now that all the rock is ice: snow on the floors, then crystals and torches on the snow.
        var floors = new List<(int x, int y)>();
        var openCells = 0;
        for (int lx = 0; lx < area.Width; lx++)
        {
            for (int ly = 0; ly < area.Height; ly++)
            {
                if (depth[lx, ly] < 0) continue;

                var x = area.X + lx;
                var y = area.Y + ly;
                if (context.IsSolidBlock(x, y) || HasLiquid(context, x, y)) continue;

                openCells++;
                if (y + 1 < context.Height && IsIce(context, x, y + 1) && ly + 1 < area.Height && depth[lx, ly + 1] >= 0)
                {
                    context.PlaceBlock(WorldLayer.Foreground, x, y + 1, Snow);
                    if (IsEmpty(context, x, y)) floors.Add((x, y));
                }
            }
        }

        PlaceDecorations(context, rnd, floors, openCells);
    }

    /// <summary>
    /// Turns rock into ice and gives open cells an icy background. Water freezes over at its surface only,
    /// so there may still be cold water under the ice.
    /// </summary>
    private static void FreezeCell(WorldContext context, FastNoiseLite glacierNoise, int x, int y, double depth)
    {
        var layer = glacierNoise.GetNoise(x, y) > 0.45
            ? Glacier
            : IceLayers[Math.Min(IceLayers.Length - 1, (int)(depth * IceLayers.Length * 1.3))];

        var foreground = context.Data.Blocks[(int)WorldLayer.Foreground, x, y]?.Block ?? PixelBlock.Empty;
        if (IsRock(foreground))
        {
            context.PlaceBlock(WorldLayer.Foreground, x, y, layer.Foreground);
        }

        context.PlaceBlock(WorldLayer.Background, x, y, layer.Background);

        if (IsWater(context, x, y) && !IsWater(context, x, y - 1))
        {
            context.PlaceBlock(WorldLayer.Overlay, x, y, Empty);
            context.PlaceBlock(WorldLayer.Foreground, x, y, FrozenWater);
        }
    }

    private static void PlaceDecorations(WorldContext context, Random rnd, List<(int x, int y)> floors, int openCells)
    {
        for (int i = floors.Count - 1; i > 0; i--)
        {
            var j = rnd.Next(i + 1);
            (floors[i], floors[j]) = (floors[j], floors[i]);
        }

        var target = Math.Max(2, openCells / CellsPerTorch);
        var torches = new List<(int x, int y)>();

        foreach (var spot in floors)
        {
            if (torches.Count < target && !torches.Any(t => Math.Abs(t.x - spot.x) < TorchSpacing && Math.Abs(t.y - spot.y) < TorchSpacing))
            {
                context.PlaceBlock(WorldLayer.Foreground, spot.x, spot.y, Torch);
                torches.Add(spot);
            }
            else if (rnd.NextDouble() < CrystalChance)
            {
                context.PlaceBlock(WorldLayer.Foreground, spot.x, spot.y, Crystals[rnd.Next(Crystals.Length)]);
            }
        }
    }

    /// <summary>Plain rock that may freeze. Ores, gems and minerals stay as they are.</summary>
    private static bool IsRock(PixelBlock block)
    {
        var name = block.ToString();
        return name.StartsWith("Brick") || name.StartsWith("Stone") || block == PixelBlock.MineStoneBrown;
    }

    private static bool IsIce(WorldContext context, int x, int y)
    {
        var block = context.Data.Blocks[(int)WorldLayer.Foreground, x, y]?.Block;
        return block != null && (block.Value.ToString().StartsWith("WinterIce") || block == PixelBlock.WinterGlacier);
    }

    private static bool IsEmpty(WorldContext context, int x, int y)
    {
        var block = context.Data.Blocks[(int)WorldLayer.Foreground, x, y];
        return block == null || block.Block == PixelBlock.Empty;
    }

    private static bool HasLiquid(WorldContext context, int x, int y)
    {
        var overlay = context.Data.Blocks[(int)WorldLayer.Overlay, x, y];
        return overlay != null && overlay.Block != PixelBlock.Empty;
    }

    private static bool IsWater(WorldContext context, int x, int y)
    {
        if (y < 0 || y >= context.Height) return false;
        return context.Data.Blocks[(int)WorldLayer.Overlay, x, y]?.Block == PixelBlock.LiquidWater;
    }

    private static void ConfigureZone(Zone settings)
    {
        settings.Lighting = ZoneLightingState.On;
        settings.LightColor = Color.FromArgb(0x4A, 0x66, 0x80);
        settings.LightFeatherTop = 150;
        settings.LightFeatherRight = 150;
        settings.LightFeatherBottom = 150;
        settings.LightFeatherLeft = 150;
        settings.LightSmoothing = 125;
        settings.LightMarginTop = 150;
        settings.LightMarginRight = 150;
        settings.LightMarginBottom = 150;
        settings.LightMarginLeft = 150;

        settings.PlayerLight = ZonePlayerLightState.On;
        settings.PlayerLightRadius = 384;
        settings.PlayerLightStrength = 100;
        settings.PlayerLightColor = Color.FromArgb(0xDC, 0xF0, 0xFF);

        // Thin, slow, white fog.
        settings.Fog = ZoneFogState.On;
        settings.FogColor = Color.FromArgb(0xE6, 0xF4, 0xFF);
        settings.FogOpacity = 60;
        settings.FogDensity = 30;
        settings.FogSpeed = 10;
        settings.FogDirection = 90;
        settings.FogFeatherTop = 128;
        settings.FogFeatherRight = 128;
        settings.FogFeatherBottom = 128;
        settings.FogFeatherLeft = 128;
        settings.FogSmoothing = 125;
    }
}
