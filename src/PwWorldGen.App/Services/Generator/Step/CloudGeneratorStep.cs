using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Services.Generator.Step;

public class CloudGeneratorStep : IWorldGeneratorStep
{
    public string StepName => "Clouds";
    public void Apply(WorldContext context)
    {
        int aboveTerrainHeight = 20;
        
        for (int x = 0; x < context.Width; x++)
        {
            var cloudChance = context.Rnd.NextDouble();
            if (cloudChance < 0.15 * context.Options.CloudAmountModifier)
            {
                // Space available above the terrain for clouds; skip columns where the terrain is too high.
                int availableHeight = context.TerrainHeight[x] - aboveTerrainHeight;
                if (availableHeight <= 0) continue;

                GenerateCloud(context, x, Math.Max(10, availableHeight - context.Rnd.Next(availableHeight)), (int) context.Rnd.NextInt64(5) + 2);
            }
        }
    }
    
    private void GenerateCloud(WorldContext context, int x, int y, int size)
    {
        // Method to place a block: _worldMap.PlaceBlock(x, y + dy, new BasicBlock(PixelBlock.<BLOCKNAME>));
        // Available blocks:
        // CloudWhiteCenter,
        // CloudWhiteTop,
        // CloudWhiteBottom,
        // CloudWhiteLeft,
        // CloudWhiteRight,
        // CloudWhiteTopRight,
        // CloudWhiteTopLeft,
        // CloudWhiteBottomLeft,
        // CloudWhiteBottomRight,

        Random random = context.Rnd;

        double width = size * 1.5;  // Wider
        double height = size * 0.75; // Flatter

        for (int dx = -(int)width; dx <= (int)width; dx++)
        {
            for (int dy = -(int)height; dy <= (int)height; dy++)
            {
                double normalizedDistance = Math.Sqrt((dx * dx) / (width * width) + (dy * dy) / (height * height));

                if (normalizedDistance <= 1.0)
                {
                    // Chance to skip blocks near the edge to make it more irregular
                    double edgeThreshold = normalizedDistance; // Closer to 1.0 near the edge
                    if (random.NextDouble() > edgeThreshold * 0.85) // 0.8 adjusts how "gappy" the edges are
                    {
                        context.PlaceBlock(WorldLayer.Foreground, x + dx, y - dy, new FlexBlock(PixelBlock.CloudWhiteCenter));
                    }
                }
            }
        }
    }
}