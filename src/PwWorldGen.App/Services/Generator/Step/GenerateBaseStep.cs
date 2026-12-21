using System.Drawing;
using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;
using PixelPilot.Client.World.Zones;

namespace PwWorldGen.App.Services.Generator.Step;

public class GenerateBaseStep : IWorldGeneratorStep
{
    public const string AboveGroundZoneName = "Above Ground";
    public const string UnderGroundZoneName = "Under Ground";

    private const int AboveGroundHue = 200;
    private const int UnderGroundHue = 30;
    private const int PlayerLightStrengthMax = 100;

    public string StepName => "Base";

    public void Apply(WorldContext context)
    {
        FastNoiseLite noise = context.CreateNoise();
        noise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);

        double minFreq = 0.005;
        double maxFreq = 0.030;
        
        var freq = (minFreq + (context.Rnd.NextDouble() * (maxFreq - minFreq))) * context.Options.GroundFreqModifier;
        noise.SetFrequency((float) freq);

        context.GetZone(AboveGroundZoneName, AboveGroundHue);
        ConfigureUnderGroundZone(context.GetZone(UnderGroundZoneName, UnderGroundHue).Settings);
        
        for (int x = 0; x < context.Width; x++)
        {
            var y = noise.GetNoise(40, x);
            var blockY = Math.Max((int) (y * 10 * context.Options.GroundMaxVariationModifier + context.Options.GroundBaseY), 0);

            // Store for later use.
            context.TerrainHeight[x] = blockY;
            
            GenerateSlice(context, x, blockY);
        }

        ApplyGrassEdges(context);

        // Picked after terrain generation so the terrain for a given seed stays the same.
        context.GetZone(UnderGroundZoneName).Settings.LightColor = PickLightColor(context);
    }

    /// <summary>
    /// Picks a gray overlay color with a brightness between the configured min and max (0-100).
    /// White means no darkness, black means fully dark.
    /// </summary>
    private static Color PickLightColor(WorldContext context)
    {
        var min = Math.Clamp(context.Options.LightMinBrightness, 0, 100);
        var max = Math.Clamp(context.Options.LightMaxBrightness, 0, 100);
        if (min > max) (min, max) = (max, min);

        var brightness = min + context.Rnd.NextDouble() * (max - min);
        var value = (int)Math.Round(brightness / 100.0 * 255);
        return Color.FromArgb(value, value, value);
    }

    /// <summary>
    /// Uses left/right grass pieces where a neighbouring column is lower, exposing the side of the grass.
    /// </summary>
    private void ApplyGrassEdges(WorldContext context)
    {
        for (int x = 1; x < context.Width - 1; x++)
        {
            var y = context.TerrainHeight[x];

            // Higher y = lower terrain.
            var leftOpen = context.TerrainHeight[x - 1] > y;
            var rightOpen = context.TerrainHeight[x + 1] > y;

            // A single-column peak has no matching piece; keep it as middle.
            if (leftOpen == rightOpen) continue;

            var edge = leftOpen ? PixelBlock.GrassBrickLeft : PixelBlock.GrassBrickRight;
            context.Data.Blocks[(int)WorldLayer.Foreground, x, y] = new FlexBlock(edge);
        }
    }
    
    
    private static void ConfigureUnderGroundZone(Zone settings)
    {
        settings.Lighting = ZoneLightingState.On;
        settings.LightFeatherTop = 256;
        settings.LightFeatherRight = 256;
        settings.LightFeatherBottom = 256;
        settings.LightFeatherLeft = 256;
        settings.LightSmoothing = 125;

        settings.PlayerLight = ZonePlayerLightState.On;
        settings.PlayerLightRadius = 512;
        settings.PlayerLightStrength = PlayerLightStrengthMax;
        settings.PlayerLightColor = Color.FromArgb(0xFF, 0xFA, 0xCF);
    }

    public void GenerateSlice(WorldContext context, int x, int y)
    {
        context.Data.Blocks[(int)WorldLayer.Foreground, x, y] = new FlexBlock(PixelBlock.GrassBrickMiddle);
        context.Data.Blocks[(int)WorldLayer.Background, x, y] = new FlexBlock(PixelBlock.GardenGrassBg);

        FastNoiseLite noise = context.CreateNoise();
        noise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
        noise.SetFrequency(0.01f);

        var aboveGround = context.GetZone(AboveGroundZoneName);
        var underGround = context.GetZone(UnderGroundZoneName);
        for (int wy = 0; wy < context.Height; wy++)
        {
            if (wy < y)
            {
                aboveGround.Add(x, wy);
            }
            else
            {
                underGround.Add(x, wy);
            }
        }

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