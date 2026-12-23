using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Services.Generator.Step;

public class HugeTreeStep : IWorldGeneratorStep
{
    public string StepName => "HugeTree";

    public void Apply(WorldContext context)
    {
        var spawnChance = context.Rnd.NextDouble();
        
        var amount = context.Rnd.Next(Math.Max(0, (int)(4 * context.Options.HugeTreeSpawnModifier)));
        var minHeight = Math.Max(1, context.Options.HugeTreeMinHeight);
        var maxHeight = Math.Max(minHeight, context.Options.HugeTreeMaxHeight);

        for (int i = 0; i < amount; i++)
        {
            var padding = 25;
            var x = context.Rnd.Next(context.Width - 2 * padding) + padding;
            var y = context.TerrainHeight[x] + 5;

            var height = minHeight + context.Rnd.Next(maxHeight - minHeight + 1);
        
            CreateHugeTree(context, x, y, height);
        }
    }

    public void CreateHugeTree(WorldContext context, int x, int y, int height)
    {
        var woodPairs = new (PixelBlock Foreground, PixelBlock Background)[]
        {
            (PixelBlock.EnvironmentLog, PixelBlock.EnvironmentLogBg),
        };

        var leavesPairs = new (PixelBlock Foreground, PixelBlock Background)[]
        {
            (PixelBlock.BasicGreen, PixelBlock.BasicGreenBg),
            (PixelBlock.GardenLeaves, PixelBlock.GardenLeavesBg),
            (PixelBlock.BrickGreen, PixelBlock.BrickGreenBg),
            (PixelBlock.KeyGreenDoor, PixelBlock.BasicGreenBg),
        };

        var random = context.Rnd;

        var woodPair = woodPairs[random.Next(woodPairs.Length)];

        int trunkWidth = random.Next(3, 6);

        // -----------------------------
        // MAIN TRUNK
        // -----------------------------
        for (int dy = 0; dy < height; dy++)
        {
            // Natural trunk curvature
            int curveOffset =
                (int)MathF.Sin(dy * 0.12f) * random.Next(0, 2);

            // Slight taper near top
            int currentWidth = trunkWidth;
            if (dy > height * 0.6f)
                currentWidth--;

            if (dy > height * 0.8f)
                currentWidth--;

            currentWidth = Math.Max(1, currentWidth);

            for (int dx = -currentWidth / 2; dx <= currentWidth / 2; dx++)
            {
                int px = x + dx + curveOffset;

                // Hollow-ish center randomness
                bool placeForeground =
                    dy < 3 ||
                    dx == -currentWidth / 2 ||
                    dx == currentWidth / 2 ||
                    random.NextDouble() > 0.45;

                if (placeForeground && !context.IsSolidBlock(px, y - dy))
                {
                    context.PlaceBlock(
                        WorldLayer.Foreground,
                        px,
                        y - dy,
                        new FlexBlock(woodPair.Foreground));
                }

                context.PlaceBlock(
                    WorldLayer.Background,
                    px,
                    y - dy,
                    new FlexBlock(woodPair.Background));
            }
        }

        // -----------------------------
        // LARGE PRIMARY BRANCHES
        // -----------------------------
        int branchCount = random.Next(5, 9);

        for (int i = 0; i < branchCount; i++)
        {
            int startY = random.Next(height / 3, height - 6);

            int direction = random.Next(2) == 0 ? -1 : 1;

            float angle =
                (float)(random.NextDouble() * 0.8 + 0.2f);

            int branchLength = random.Next(8, 16);

            GenerateBranch(
                context,
                x,
                y - startY,
                direction,
                angle,
                branchLength,
                3,
                woodPair,
                leavesPairs,
                random);
        }

        // -----------------------------
        // MASSIVE TOP CANOPY
        // -----------------------------
        int canopyRadius = random.Next(8, 14);

        GenerateLeafBlob(
            context,
            x,
            y - height,
            canopyRadius,
            leavesPairs,
            random);
    }

    private void GenerateBranch(
        WorldContext context,
        int startX,
        int startY,
        int direction,
        float angle,
        int length,
        int thickness,
        (PixelBlock Foreground, PixelBlock Background) woodPair,
        (PixelBlock Foreground, PixelBlock Background)[] leavesPairs,
        Random random)
    {
        float x = startX;
        float y = startY;

        for (int i = 0; i < length; i++)
        {
            x += direction;
            y -= angle;

            int ix = (int)MathF.Round(x);
            int iy = (int)MathF.Round(y);

            // Taper branch
            int currentThickness =
                Math.Max(1, thickness - (i * thickness / length) - 1);

            for (int dx = -currentThickness; dx <= currentThickness; dx++)
            {
                for (int dy = -currentThickness; dy <= currentThickness; dy++)
                {
                    if (dx * dx + dy * dy > currentThickness * currentThickness)
                        continue;
                    
                    // Hollow-ish center randomness
                    bool placeForeground = random.NextDouble() > 0.2;

                    if (placeForeground)
                    {
                        context.PlaceBlock(
                            WorldLayer.Foreground,
                            ix + dx,
                            iy + dy,
                            new FlexBlock(woodPair.Foreground));
                    }

                    context.PlaceBlock(
                        WorldLayer.Background,
                        ix + dx,
                        iy + dy,
                        new FlexBlock(woodPair.Background));
                }
            }

            // Secondary branches
            if (i > length / 3 && random.NextDouble() < 0.12)
            {
                GenerateBranch(
                    context,
                    ix,
                    iy,
                    direction,
                    angle + (float)(random.NextDouble() * 0.8 - 0.4),
                    length / 2,
                    Math.Max(1, thickness - 1),
                    woodPair,
                    leavesPairs,
                    random);
            }

            // Leaf clusters toward end
            if (i > length * 0.6f)
            {
                if (random.NextDouble() < 0.35)
                {
                    GenerateLeafBlob(
                        context,
                        ix,
                        iy,
                        random.Next(2, 5),
                        leavesPairs,
                        random);
                }
            }
        }

        // Final leaf cluster
        GenerateLeafBlob(
            context,
            (int)x,
            (int)y,
            random.Next(4, 7),
            leavesPairs,
            random);
    }

    private void GenerateLeafBlob(
        WorldContext context,
        int centerX,
        int centerY,
        int radius,
        (PixelBlock Foreground, PixelBlock Background)[] leavesPairs,
        Random random)
    {
        var pickNoise = context.CreateNoise();
        pickNoise.SetFrequency(0.1f);
        
        var getLeavesPair = (int x, int y) =>
        {
            double n = (pickNoise.GetNoise(x, y) + 1.0) / 2.0; // expected 0..1

            int count = leavesPairs.Length;

            // map [0,1) -> [0,count)
            int idx = (int)(n * count);

            // safety clamp for edge case when n == 1
            if (idx >= count)
                idx = count - 1;

            return leavesPairs[idx];
        };
        
        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                float dist =
                    MathF.Sqrt(dx * dx + dy * dy);

                // Organic edge noise
                float noise =
                    (float)(random.NextDouble() * 1.5f);

                if (dist > radius - noise)
                    continue;

                // Random holes for natural look
                if (random.NextDouble() < 0.08)
                    continue;

                int px = centerX + dx;
                int py = centerY + dy;
                
                var pair = getLeavesPair(px, py);

                context.PlaceBlock(
                    WorldLayer.Foreground,
                    px,
                    py,
                    new FlexBlock(pair.Foreground));

                context.PlaceBlock(
                    WorldLayer.Background,
                    px,
                    py,
                    new FlexBlock(pair.Background));
            }
        }
    }
}