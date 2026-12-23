using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Services.Generator.Step;

public class LiquidPoolStep : WorldGeneratorStepBase
{
    public override string StepName => "Liquid Pools";
    
    public override void Apply(WorldContext context)
    {
        var random = context.Rnd;
        var sizeModifier = context.Options.LiquidPoolSizeModifier;

        var liquids = new List<PixelBlock>();
        if (context.Options.LavaPools) liquids.Add(PixelBlock.LiquidLava);
        if (context.Options.ToxicPools) liquids.Add(PixelBlock.LiquidWaste);
        if (context.Options.WaterPools) liquids.Add(PixelBlock.LiquidWater);

        // Own random source for the liquid type, so a seed always gets the same liquids.
        var liquidRnd = new Random(unchecked(context.Seed * 31 + 0x1C3D));

        int cavernCount = (int) (context.Rnd.Next(2, 20) * context.Options.LiquidPoolCountModifier);

        for (int i = 0; i < cavernCount; i++)
        {
            int centerX = random.Next(0, context.Width);
            int centerY = random.Next(context.Options.GroundBaseY + 5, context.Height);

            float radiusX = (float)(random.Next(10, 15) * sizeModifier);
            float radiusY = (float)(random.Next(4, 8) * sizeModifier);

            if (liquids.Count == 0 || radiusX < 1 || radiusY < 1) continue;

            var liquidBlock = new FlexBlock(liquids[liquidRnd.Next(liquids.Count)]);
            CreateEllipse(context, centerX, centerY, radiusX, radiusY, liquidBlock);
        }
    }
    
    private void CreateEllipse(
        WorldContext context,
        int centerX,
        int centerY,
        float radiusX,
        float radiusY,
        FlexBlock liquidBlock)
    {
        var noise = context.CreateNoise();
        noise.SetFrequency(0.5f);

        var bottomBlocks = new List<(FlexBlock foreground, FlexBlock background)>()
        {
            (new FlexBlock(PixelBlock.BasicBlack), new FlexBlock(PixelBlock.BasicBlackBg)),
            (new FlexBlock(PixelBlock.BasicGray), new FlexBlock(PixelBlock.BasicGrayBg)),
            (new FlexBlock(PixelBlock.BrickGray), new FlexBlock(PixelBlock.BrickGrayBg)),
            (new FlexBlock(PixelBlock.BrickBlack), new FlexBlock(PixelBlock.BrickBlackBg)),
        };
        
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

        if (liquidBlock.Block == PixelBlock.LiquidWaste)
        {
            PlaceToxicMarkers(context, centerX, minX, maxX, minY, maxY);
        }
    }

    /// <summary>
    /// Places a toxic waste barrel on one side of the pool and a toxic sign on the other, so players see the danger.
    /// </summary>
    private void PlaceToxicMarkers(WorldContext context, int centerX, int minX, int maxX, int minY, int maxY)
    {
        var barrelOnLeft = context.Rnd.Next(2) == 0;

        var left = FindFloorSpot(context, minX, centerX, 1, minY, maxY);
        var right = FindFloorSpot(context, maxX, centerX, -1, minY, maxY);

        var barrelSpot = barrelOnLeft ? left : right;
        var signSpot = barrelOnLeft ? right : left;

        if (barrelSpot is { } barrel)
        {
            context.PlaceBlock(WorldLayer.Foreground, barrel.x, barrel.y, new FlexBlock(PixelBlock.ToxicWasteBarrelOn));

            // Sometimes a second barrel, one column towards the pool.
            var nextX = barrel.x + (barrelOnLeft ? 1 : -1);
            if (context.Rnd.NextDouble() < 0.5 && IsFloorSpot(context, nextX, barrel.y))
            {
                context.PlaceBlock(WorldLayer.Foreground, nextX, barrel.y, new FlexBlock(PixelBlock.ToxicWasteBarrelOn));
            }
        }

        if (signSpot is { } sign)
        {
            context.PlaceBlock(WorldLayer.Foreground, sign.x, sign.y, new FlexBlock(PixelBlock.SwampSignToxic));
        }
    }

    /// <summary>
    /// Walks columns from <paramref name="startX"/> towards <paramref name="endX"/> and returns the first
    /// open, dry cell that stands on solid ground.
    /// </summary>
    private (int x, int y)? FindFloorSpot(WorldContext context, int startX, int endX, int step, int minY, int maxY)
    {
        for (int x = startX; x != endX; x += step)
        {
            for (int y = minY; y <= maxY; y++)
            {
                if (IsFloorSpot(context, x, y))
                {
                    return (x, y);
                }
            }
        }

        return null;
    }

    private bool IsFloorSpot(WorldContext context, int x, int y)
    {
        if (x < 0 || x >= context.Width || y < 0 || y + 1 >= context.Height) return false;
        if (context.IsSolidBlock(x, y) || !context.IsSolidBlock(x, y + 1)) return false;

        var overlay = context.Data.Blocks[(int)WorldLayer.Overlay, x, y];
        return overlay == null || overlay.Block == PixelBlock.Empty;
    }
}