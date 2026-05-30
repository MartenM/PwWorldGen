using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Services.Generator.Step.Structures;

public class WorldSpawn : IWorldGeneratorStep
{
    public WorldSpawn()
    {
        
    }

    public string StepName => "Spawn";

    public void Apply(WorldContext context)
    {
        int attempts = 0;
        while (true)
        {
            if (attempts > 10)
            {
               throw new Exception("Could not create spawn. Too many attempts.");
                break;
            }
            
            attempts++;

            var borderPadding = 10;
            
            var x = context.Rnd.Next(context.Width - borderPadding * 2) + borderPadding;
            var y = context.TerrainHeight[x];

            var spawnClear = true;
            for (int dy = 0; dy < 5; dy++)
            {
                if (context.IsSolidBlock(x, y - dy))
                {
                    spawnClear = false;
                    break;
                }
            }

            if (spawnClear && attempts < 8)
            {
                continue;
            }
            

           //
            // Palette
            //
            int halfSize = 6;

            var baseBlock = PixelBlock.BasicGray;
            var trimBlock = PixelBlock.BeveledYellow;
            var accentBlock = PixelBlock.MineralsOrange;
            var pillarBlock = PixelBlock.DungeonPillarMiddleGray;

            //
            // 1. CLEAR AREA
            //
            for (int dx = -halfSize; dx <= halfSize; dx++)
            {
                for (int dy = -6; dy <= 0; dy++)
                {
                    context.PlaceBlock(WorldLayer.Foreground, x + dx, y + dy, new FlexBlock(PixelBlock.Empty));
                }
            }

            //
            // 2. PLATFORM
            //
            for (int dx = -4; dx <= 4; dx++)
            {
                context.PlaceBlock(WorldLayer.Foreground, x + dx, y, new FlexBlock(baseBlock),true);
            }

            //
            // 3. TRIM + ACCENT
            //
            context.PlaceBlock(WorldLayer.Foreground, x - 4, y, new FlexBlock(trimBlock), true);
            context.PlaceBlock(WorldLayer.Foreground, x + 4, y, new FlexBlock(trimBlock), true);
            context.PlaceBlock(WorldLayer.Foreground, x, y, new FlexBlock(accentBlock), true);

            //
            // 4. SPAWN OBJECT
            //
            context.PlaceBlock(
                WorldLayer.Foreground,
                x,
                y - 2,
                new FlexBlock(PixelBlock.ToolSpawnLobby), true);

            //
            // 5. SURFACE PILLARS (pure decoration, no underground support)
            //
            int pillarHeight = 3;

            int[,] pillarPositions = new int[,]
            {
                { -3, 0 },
                {  3, 0 },
            };

            for (int i = 0; i < pillarPositions.GetLength(0); i++)
            {
                int px = x + pillarPositions[i, 0];
                int pz = y + pillarPositions[i, 1];

                for (int py = 1; py <= pillarHeight; py++)
                {
                    context.PlaceBlock(
                        WorldLayer.Foreground,
                        px,
                        pz - py,
                        new FlexBlock(pillarBlock), true);
                }

                // cap
                context.PlaceBlock(
                    WorldLayer.Foreground,
                    px,
                    pz - pillarHeight - 1,
                    new FlexBlock(trimBlock), true);
            }

            //
            // 6. SPAWN RING DETAIL
            //
            for (int dx = -1; dx <= 1; dx++)
            {
                context.PlaceBlock(
                    WorldLayer.Foreground,
                    x + dx,
                    y - 1,
                    new FlexBlock(trimBlock), true);
            }

            break;
        }
    }
}