using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Services.Generator.Step;

public class GenerateSimpleFoliage : IWorldGeneratorStep
{
    public string StepName => "Simple Foliage";
    public void Apply(WorldContext context)
    {
        for (int x = 0; x < context.Width; x++)
        {
            // Check if there is a block beneath:
            if (!context.IsSolidBlock(x, context.TerrainHeight[x])) continue;
            
            // If decorated:
            var decoChance = context.Rnd.NextDouble();
            
            var decoModifier = context.Rnd.NextDouble() / 5;
            var treeModifier = decoModifier + context.Rnd.NextDouble() / 5;
            
            var decoList = new List<PixelBlock>()
            {
                PixelBlock.MeadowYellowFlower,
                PixelBlock.MeadowSmallBush,
                PixelBlock.BeachDryBush,

                PixelBlock.FairytaleFlowerPink,
                PixelBlock.FairytaleFlowerOrange,
                PixelBlock.FairytaleFlowerBlue,
                PixelBlock.FairytaleMushroomDecorationOrange,
                PixelBlock.FairytaleMushroomDecorationRed,
                PixelBlock.Empty,
            };

            // At 1.0 these are the original chances: 0.4 + decoModifier and 0.5 + treeModifier.
            var decoThreshold = (0.4 + decoModifier) * context.Options.FoliageAmountModifier;
            var treeThreshold = decoThreshold + (0.1 + treeModifier - decoModifier) * context.Options.SmallTreeAmountModifier;

            if (decoChance < decoThreshold)
            {
                context.PlaceBlock(WorldLayer.Foreground, x, context.TerrainHeight[x] - 1, new FlexBlock(decoList[context.Rnd.Next(decoList.Count)]));
                continue;
            }

            if (decoChance < treeThreshold)
            {
                CreateTree(context, x, context.TerrainHeight[x] - 1, (int) context.Rnd.NextInt64(4) + 5);
                continue;
            }
        }
    }

    public void CreateTree(WorldContext context, int x, int y, int height)
    {
        // Define valid block pairs
        var woodPairs = new (PixelBlock Foreground, PixelBlock Background)[]
        {
            (PixelBlock.FactoryWood, PixelBlock.MedievalWoodBg),
            (PixelBlock.DomesticWood, PixelBlock.MedievalWoodBg),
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

        // Select random pairs
        var woodPair = woodPairs[random.Next(woodPairs.Length)];
        var leavesPair = leavesPairs[random.Next(leavesPairs.Length)];

        // Generate trunk
        for (int dy = 0; dy < height; dy++)
        {
            if (dy >= 2)
            {
                context.PlaceBlock(WorldLayer.Foreground, x, y - dy, new FlexBlock(woodPair.Foreground));
            }
            context.PlaceBlock(WorldLayer.Background, x, y - dy, new FlexBlock(woodPair.Background));
        }

        // Generate canopy
        int canopyStart = height - 2;
        int canopyHeight = (int) context.Rnd.NextInt64(2) + 2;
        for (int dy = canopyStart; dy <= canopyStart + canopyHeight; dy++)
        {
            int radius = canopyStart + canopyHeight - dy + 1; // Tapers toward top
            for (int dx = -radius; dx <= radius; dx++)
            {
                int blockX = x + dx;
                context.PlaceBlock(WorldLayer.Foreground, blockX, y - dy, new FlexBlock(leavesPair.Foreground));
                context.PlaceBlock(WorldLayer.Background, blockX, y - dy, new FlexBlock(leavesPair.Background));
            }
        }
    }
}