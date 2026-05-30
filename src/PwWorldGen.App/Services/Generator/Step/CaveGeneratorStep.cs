using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Services.Generator.Step;

public class CaveGeneratorStep : IWorldGeneratorStep
{
    public string StepName => "Caves";
    public void Apply(WorldContext context)
    {
        FastNoiseLite caveNoise = context.CreateNoise();
        caveNoise.SetNoiseType(FastNoiseLite.NoiseType.Perlin);
        caveNoise.SetFrequency(0.1f);
        
        FastNoiseLite edgeGeneration = context.CreateNoise();
        edgeGeneration.SetNoiseType(FastNoiseLite.NoiseType.Perlin);
        edgeGeneration.SetFrequency(0.3f);
        
        FastNoiseLite caveOpeningNoise = context.CreateNoise();
        caveOpeningNoise.SetNoiseType(FastNoiseLite.NoiseType.Perlin);
        caveOpeningNoise.SetFrequency(0.01f);
        
        for (int x = 0; x < context.Width; x++)
        {
            for (int y = 0; y < context.Height; y++)
            {
                var cave = caveNoise.GetNoise(x, y);
                var edge = edgeGeneration.GetNoise(x, y);
                
                if (cave > 0.15)
                {
                    if (y >= context.Height - 30)
                    {
                        context.Data.Blocks[2, x, y] = new FlexBlock(PixelBlock.LiquidLava);
                        context.Data.Blocks[(int)WorldLayer.Background, x, y] = new FlexBlock(PixelBlock.LavaDarkRedBg);
                    }
                
                    context.Data.Blocks[(int)WorldLayer.Foreground, x, y] = new FlexBlock(PixelBlock.Empty);
                    continue;
                }
                
                if (cave > 0 && edge > 0.2)
                {
                    if (y >= context.Height - 30)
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