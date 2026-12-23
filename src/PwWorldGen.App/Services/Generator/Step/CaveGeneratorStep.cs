using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Services.Generator.Step;

public class CaveGeneratorStep : IWorldGeneratorStep
{
    public string StepName => "Caves";
    public void Apply(WorldContext context)
    {
        var sizeModifier = Math.Max(0.1, context.Options.CaveSizeModifier);

        // At 1.0 these are the original thresholds (0.15 and 0); more caves lowers them, fewer raises them.
        var thresholdShift = (context.Options.CaveAmountModifier - 1.0) * 0.15;
        var caveThreshold = 0.15 - thresholdShift;
        var edgeCaveThreshold = 0.0 - thresholdShift;

        var lavaStartY = context.Height - Math.Max(0, context.Options.LavaLayerHeight);

        FastNoiseLite caveNoise = context.CreateNoise();
        caveNoise.SetNoiseType(FastNoiseLite.NoiseType.Perlin);
        caveNoise.SetFrequency((float)(0.1 / sizeModifier));
        
        FastNoiseLite edgeGeneration = context.CreateNoise();
        edgeGeneration.SetNoiseType(FastNoiseLite.NoiseType.Perlin);
        edgeGeneration.SetFrequency((float)(0.3 / sizeModifier));
        
        for (int x = 0; x < context.Width; x++)
        {
            for (int y = 0; y < context.Height; y++)
            {
                var cave = caveNoise.GetNoise(x, y);
                var edge = edgeGeneration.GetNoise(x, y);
                
                if (cave > caveThreshold)
                {
                    if (y >= lavaStartY)
                    {
                        context.Data.Blocks[2, x, y] = new FlexBlock(PixelBlock.LiquidLava);
                        context.Data.Blocks[(int)WorldLayer.Background, x, y] = new FlexBlock(PixelBlock.LavaDarkRedBg);
                    }
                
                    context.Data.Blocks[(int)WorldLayer.Foreground, x, y] = new FlexBlock(PixelBlock.Empty);
                    continue;
                }
                
                if (cave > edgeCaveThreshold && edge > 0.2)
                {
                    if (y >= lavaStartY)
                    {
                        context.Data.Blocks[2, x, y] = new FlexBlock(PixelBlock.LiquidLava);
                        context.Data.Blocks[(int)WorldLayer.Background, x, y] = new FlexBlock(PixelBlock.LavaDarkRedBg);
                    }
                
                    context.Data.Blocks[(int)WorldLayer.Foreground, x, y] = new FlexBlock(PixelBlock.Empty);
                    continue;
                }
            }
        }

    }
}