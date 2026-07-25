using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Services.Generator.Step;

public class LiquidPoolStep : WorldGeneratorStepBase
{
    public override string StepName => "Liquid Pools";
    
    public override void Apply(WorldContext context)
    {
        var random = context.Rnd;

        int cavernCount = (int) (context.Rnd.Next(2, 20) * context.Options.LiquidPoolCountModifier);

        for (int i = 0; i < cavernCount; i++)
        {
            int centerX = random.Next(0, context.Width);
            int centerY = random.Next(context.Options.GroundBaseY + 5, context.Height);

            float radiusX = random.Next(10, 15);
            float radiusY = random.Next(4, 8);

            CreateEllipse(context, centerX, centerY, radiusX, radiusY);
        }
    }
    
    private void CreateEllipse(
        WorldContext context,
        int centerX,
        int centerY,
        float radiusX,
        float radiusY)
    {
        var noise = context.CreateNoise();
        noise.SetFrequency(0.5f);

        var liquids = new List<FlexBlock>
        {
            new FlexBlock(PixelBlock.LiquidLava),
            new FlexBlock(PixelBlock.LiquidWaste),
            new FlexBlock(PixelBlock.LiquidWater)
        };

        var bottomBlocks = new List<(FlexBlock foreground, FlexBlock background)>()
        {
            (new FlexBlock(PixelBlock.BasicBlack), new FlexBlock(PixelBlock.BasicBlackBg)),
            (new FlexBlock(PixelBlock.BasicGray), new FlexBlock(PixelBlock.BasicGrayBg)),
            (new FlexBlock(PixelBlock.BrickGray), new FlexBlock(PixelBlock.BrickGrayBg)),
            (new FlexBlock(PixelBlock.BrickBlack), new FlexBlock(PixelBlock.BrickBlackBg)),
        };
        
        var liquidBlock = liquids[new Random().Next(0, liquids.Count)];
        
        int minX = (int)(centerX - radiusX);
        int maxX = (int)(centerX + radiusX);

        int minY = (int)(centerY - radiusY);
        int maxY = (int)(centerY + radiusY);

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                float dx = (x - centerX) / radiusX;
                float dy = (y - centerY) / radiusY;
                
                float ellipseValue = dx * dx + dy * dy;
                bool isUnderPart = y >= centerY;

                if (ellipseValue <= 1f)
                {
                    if (!isUnderPart)
                    {
                        context.PlaceBlock(
                            WorldLayer.Foreground,
                            x,
                            y,
                            new FlexBlock(PixelBlock.Empty));
                        continue;
                    }
                    
                    var bottomBlockIdx = Math.Min(bottomBlocks.Count - 1, (int)(((noise.GetNoise(x, y) + 1.0f) * 0.5f) * bottomBlocks.Count));
                    var bottomBlock =  bottomBlocks[bottomBlockIdx];
                    
                    if (ellipseValue >= 0.55f)
                    {
                        context.PlaceBlock(
                            WorldLayer.Foreground,
                            x,
                            y,
                            bottomBlock.foreground);
                        continue;
                    }
                    
                    context.PlaceBlock(
                        WorldLayer.Foreground,
                        x,
                        y,
                        new FlexBlock(PixelBlock.Empty));
                        
                    context.PlaceBlock(
                        WorldLayer.Overlay,
                        x,
                        y,
                        liquidBlock);
                    
                    context.PlaceBlock(
                        WorldLayer.Background,
                        x,
                        y,
                        bottomBlock.background);
                }
            }
        }
    }
}