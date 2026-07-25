using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Services.Generator.Step;

public class GenerateBaseStep : IWorldGeneratorStep
{
    public string StepName => "Base";
    
    public void Apply(WorldContext context)
    {
        FastNoiseLite noise = context.CreateNoise();
        noise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);

        double minFreq = 0.005;
        double maxFreq = 0.030;
        
        var freq = (minFreq + (context.Rnd.NextDouble() * (maxFreq - minFreq))) * context.Options.GroundFreqModifier;
        noise.SetFrequency((float) freq);
        
        for (int x = 0; x < context.Width; x++)
        {
            var y = noise.GetNoise(40, x);
            var blockY = Math.Max((int) (y * 10 * context.Options.GroundMaxVariationModifier + context.Options.GroundBaseY), 0);

            // Store for later use.
            context.TerrainHeight[x] = blockY;
            
            GenerateSlice(context, x, blockY);
        }
    }
    
    
    public void GenerateSlice(WorldContext context, int x, int y)
    {
        context.Data.Blocks[(int)WorldLayer.Foreground, x, y] = new FlexBlock(PixelBlock.GrassBrickMiddle);
        context.Data.Blocks[(int)WorldLayer.Background, x, y] = new FlexBlock(PixelBlock.GardenGrassBg);

        FastNoiseLite noise = context.CreateNoise();
        noise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        noise.SetFrequency(0.01f);
        
        // Sky
        for (int wy = 0; wy < y; wy++)
        {
            context.Data.Blocks[(int)WorldLayer.Background, x, wy] = new FlexBlock(PixelBlock.PastelBlueBg);
            context.Data.Blocks[(int)WorldLayer.Foreground, x, wy] = new FlexBlock(PixelBlock.Empty);
        }
        
        for (int dy = 1; dy < context.Height - y; dy++)
        {
            var scatter = context.Rnd.Next(5);
            if (dy + scatter + noise.GetNoise(dy, x) * 10 - 5 < 10)
            {
                context.Data.Blocks[(int)WorldLayer.Foreground, x, y + dy] = new FlexBlock(PixelBlock.BrickBrown);
                context.Data.Blocks[(int)WorldLayer.Background, x, y + dy] = new FlexBlock(PixelBlock.BrickBrownBg);
            }
            else if (dy + scatter + noise.GetNoise(dy, x) * 10 - 5 < 15)
            {
                context.Data.Blocks[(int)WorldLayer.Foreground, x, y + dy] = new FlexBlock(PixelBlock.BrickOlive);
                context.Data.Blocks[(int)WorldLayer.Background, x, y + dy] = new FlexBlock(PixelBlock.BrickOliveBg);
            }
            else if (dy + scatter < 25 + noise.GetNoise(dy, x) * 5)
            {
                context.Data.Blocks[(int)WorldLayer.Foreground, x, y + dy] = new FlexBlock(PixelBlock.BrickRed);
                context.Data.Blocks[(int)WorldLayer.Background, x, y + dy] = new FlexBlock(PixelBlock.BrickRedBg);
            } else if (dy + scatter < context.Height - y - 40)
            {
                context.Data.Blocks[(int)WorldLayer.Foreground, x, y + dy] = new FlexBlock(PixelBlock.BrickGray);
                context.Data.Blocks[(int)WorldLayer.Background, x, y + dy] = new FlexBlock(PixelBlock.BrickGrayBg);
            }
            else
            {
                context.Data.Blocks[(int)WorldLayer.Foreground, x, y + dy] = new FlexBlock(PixelBlock.BrickBlack);
                context.Data.Blocks[(int)WorldLayer.Background, x, y + dy] = new FlexBlock(PixelBlock.BrickBlackBg);
            }
        }
    }
}