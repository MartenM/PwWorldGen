using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Services.Generator.Step;

public class WaterBodiesStep : IWorldGeneratorStep
{
    public string StepName { get; }
    public void Apply(WorldContext context)
    {
        var noise = context.CreateNoise();
        noise.SetNoiseType(FastNoiseLite.NoiseType.Perlin);
        noise.SetFrequency(0.03f);


        for (int x = 0; x < context.Width; x++)
        {
            for (int y = context.TerrainHeight[x] + 10; y < context.Height; y++)
            {
                var noiseValue = noise.GetNoise(x, y);
                if (noiseValue > 0.4f)
                {
                    if (context.IsSolidBlock(x, y))
                    {
                        continue;
                    }
                    
                    context.Data.Blocks[(int)WorldLayer.Overlay, x, y] = new FlexBlock(PixelBlock.LiquidWater);
                }
            }
        }
    }
}