using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Services.Generator.Step;

/// <summary>
/// Scatters small ore clusters through the deep stone, banded by depth:
/// copper near the top, then silver, gold, and gems/minerals at the bottom.
/// Ores only replace <see cref="PixelBlock.BrickGray"/> and <see cref="PixelBlock.BrickBlack"/>,
/// so they never show up in the dirt layers or above ground.
/// </summary>
public class OreVeinsStep : WorldGeneratorStepBase
{
    /// <summary>
    /// One ore band. Depth is a fraction of the underground: 0 = surface, 1 = world bottom.
    /// </summary>
    private record OreBand(float MinDepth, float MaxDepth, int MinSize, int MaxSize, PixelBlock[] Blocks);

    private static readonly OreBand[] Bands =
    {
        new(0.10f, 0.45f, 4, 9, new[] { PixelBlock.BrickWhite }),
        new(0.35f, 0.65f, 3, 8, new[] { PixelBlock.MetalSilver }),
        new(0.55f, 0.85f, 3, 6, new[] { PixelBlock.MetalGold }),
        new(0.75f, 1.00f, 2, 5, new[]
        {
            PixelBlock.GemstoneBlack, PixelBlock.GemstoneBlue, PixelBlock.GemstoneCyan, PixelBlock.GemstoneGreen,
            PixelBlock.GemstonePurple, PixelBlock.GemstoneRed, PixelBlock.GemstoneWhite, PixelBlock.GemstoneYellow
        }),
    };

    /// <summary>
    /// Roughly one cluster attempt per this many underground cells.
    /// </summary>
    private const int CellsPerCluster = 250;

    public override string StepName => "Ore Veins";

    public override void Apply(WorldContext context)
    {
        var random = context.Rnd;
        var top = context.Options.GroundBaseY;
        var span = context.Height - top;
        if (span <= 0) return;

        var clusterCount = (int)(context.Width * span / CellsPerCluster * context.Options.OreVeinCountModifier);

        for (int i = 0; i < clusterCount; i++)
        {
            int x = random.Next(0, context.Width);
            int y = random.Next(top, context.Height);

            float depth = (y - top) / (float)span;
            var band = PickBand(random, depth);
            if (band == null) continue;

            var block = band.Blocks[random.Next(band.Blocks.Length)];
            var size = (int)Math.Round(random.Next(band.MinSize, band.MaxSize + 1) * context.Options.OreVeinSizeModifier);

            PlaceCluster(context, x, y, size, block);
        }
    }

    private static OreBand? PickBand(Random random, float depth)
    {
        var candidates = Bands.Where(b => depth >= b.MinDepth && depth <= b.MaxDepth).ToList();
        return candidates.Count == 0 ? null : candidates[random.Next(candidates.Count)];
    }

    /// <summary>
    /// Random-walks from the start cell, turning host stone into ore along the way.
    /// </summary>
    private static void PlaceCluster(WorldContext context, int x, int y, int size, PixelBlock block)
    {
        var random = context.Rnd;

        for (int step = 0; step < size * 2 && size > 0; step++)
        {
            if (IsHostStone(context, x, y))
            {
                context.PlaceBlock(WorldLayer.Foreground, x, y, new FlexBlock(block));
                size--;
            }

            switch (random.Next(4))
            {
                case 0: x++; break;
                case 1: x--; break;
                case 2: y++; break;
                default: y--; break;
            }
        }
    }

    private static bool IsHostStone(WorldContext context, int x, int y)
    {
        if (x < 0 || x >= context.Width || y < 0 || y >= context.Height) return false;

        var current = context.Data.Blocks[(int)WorldLayer.Foreground, x, y];
        return current != null && (current.Block == PixelBlock.BrickGray || current.Block == PixelBlock.BrickBlack);
    }
}
