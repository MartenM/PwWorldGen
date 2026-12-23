using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Services.Generator.Step;

public class GenerateStonePatchesStep : IWorldGeneratorStep
{
    public string StepName => "Stone Patches";
    public void Apply(WorldContext context)
    {
        var noise = context.CreateNoise();
        noise.SetNoiseType(FastNoiseLite.NoiseType.Perlin);
        noise.SetFrequency(0.08f);

        var amount = context.Options.StonePatchAmountModifier;

        for (int x = 0; x < context.Width; x++)
        {
            for (int y = context.TerrainHeight[x] + (context.Height / 4); y < context.Height - 39; y++)
            {
                var noiseValue = noise.GetNoise(x + 1000, y + 1000);
                
                // Always roll, so changing the amount does not change what later steps make for a seed.
                var roll = context.Rnd.Next(context.Height);
                if (amount <= 0 || roll > y / 2 * amount) continue;
                
                if (noiseValue < 0.02)
                {
                    context.PlaceBlock(WorldLayer.Foreground, x, y, new FlexBlock(PixelBlock.StoneGray));
                    context.PlaceBlock(WorldLayer.Background, x, y, new FlexBlock(PixelBlock.StoneGrayBg));
                    continue;
                }

                if (noiseValue < 0.03)
                {
                    context.PlaceBlock(WorldLayer.Foreground, x, y, new FlexBlock(PixelBlock.StoneBlue));
                    context.PlaceBlock(WorldLayer.Background, x, y, new FlexBlock(PixelBlock.StoneBlueBg));
                    continue;
                }

                if (noiseValue < 0.04)
                {
                    context.PlaceBlock(WorldLayer.Foreground, x, y, new FlexBlock(PixelBlock.StoneGreen));
                    context.PlaceBlock(WorldLayer.Background, x, y, new FlexBlock(PixelBlock.StoneGreenBg));
                    continue;
                }

            }
        }
    }
}