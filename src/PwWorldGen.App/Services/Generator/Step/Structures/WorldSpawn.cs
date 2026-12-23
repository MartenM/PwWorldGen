using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Services.Generator.Step.Structures;

/// <summary>
/// Builds the spawn: a small pavilion on a platform, placed on the flattest bit of surface we can find.
/// The surrounding terrain is sloped towards the platform so it doesn't sit in a pit or float over a dip.
/// </summary>
public class WorldSpawn : IWorldGeneratorStep
{
    /// <summary>Half the platform width, so the platform spans x - HalfSize .. x + HalfSize.</summary>
    private const int HalfSize = 6;

    /// <summary>How many columns on each side are sloped towards the platform height.</summary>
    private const int BlendWidth = 5;

    /// <summary>Rows above the floor that are cleared for the pavilion.</summary>
    private const int ClearHeight = 10;

    /// <summary>The deepest a support column is built below the floor to reach solid ground.</summary>
    private const int MaxFoundationDepth = 15;

    private const int Candidates = 40;

    private record Theme(PixelBlock Banner, PixelBlock Torch, PixelBlock Roof, PixelBlock Flower);

    private static readonly Theme[] Themes =
    [
        new(PixelBlock.MedievalBannerRed, PixelBlock.DungeonTorchYellow, PixelBlock.MedievalRoofRedBg, PixelBlock.FairytaleFlowerPink),
        new(PixelBlock.MedievalBannerBlue, PixelBlock.DungeonTorchBlue, PixelBlock.MedievalRoofGrayBg, PixelBlock.FairytaleFlowerBlue),
        new(PixelBlock.MedievalBannerGreen, PixelBlock.DungeonTorchGreen, PixelBlock.MedievalRoofGreenBg, PixelBlock.MeadowYellowFlower),
        new(PixelBlock.MedievalBannerYellow, PixelBlock.DungeonTorchYellow, PixelBlock.MedievalRoofBrownBg, PixelBlock.FairytaleFlowerOrange),
    ];

    public string StepName => "Spawn";

    public void Apply(WorldContext context)
    {
        var x = FindLocation(context);
        var y = context.TerrainHeight[x];
        var theme = Themes[context.Rnd.Next(Themes.Length)];

        BlendTerrain(context, x, y);
        ClearArea(context, x, y);
        BuildFoundation(context, x, y);
        BuildBackWall(context, x, y, theme);
        BuildFloor(context, x, y);
        BuildDecorations(context, x, y, theme);
        FixGrassEdges(context, x - HalfSize - BlendWidth - 1, x + HalfSize + BlendWidth + 1);
    }

    /// <summary>
    /// Samples random columns and picks the one where the terrain around it is flattest.
    /// </summary>
    private static int FindLocation(WorldContext context)
    {
        var padding = HalfSize + BlendWidth + 2;
        if (context.Width <= padding * 2)
        {
            return context.Width / 2;
        }

        var bestX = -1;
        var bestScore = int.MaxValue;

        for (int i = 0; i < Candidates; i++)
        {
            var x = context.Rnd.Next(context.Width - padding * 2) + padding;
            var y = context.TerrainHeight[x];

            // Water or a cave mouth at the surface: not a good place to stand.
            if (!context.IsSolidBlock(x, y)) continue;

            var score = 0;
            for (int dx = -HalfSize - 2; dx <= HalfSize + 2; dx++)
            {
                score += Math.Abs(context.TerrainHeight[x + dx] - y);
            }

            if (score < bestScore)
            {
                bestScore = score;
                bestX = x;
            }
        }

        return bestX >= 0 ? bestX : context.Width / 2;
    }

    /// <summary>
    /// Slopes the columns beside the platform so each one is at most one block higher or lower
    /// than the one closer to the platform, giving walkable steps up and down.
    /// </summary>
    private static void BlendTerrain(WorldContext context, int x, int y)
    {
        foreach (var side in new[] { -1, 1 })
        {
            for (int k = 1; k <= BlendWidth; k++)
            {
                var col = x + side * (HalfSize + k);
                if (col < 0 || col >= context.Width) continue;

                var current = context.TerrainHeight[col];
                var target = Math.Clamp(current, y - k, y + k);
                if (target == current) continue;

                if (target > current)
                {
                    // Hill: cut it down to the target, along with the foliage that stood on it.
                    for (int wy = current - 1; wy < target; wy++)
                    {
                        context.PlaceBlock(WorldLayer.Foreground, col, wy, new FlexBlock(PixelBlock.Empty));
                        context.PlaceBlock(WorldLayer.Background, col, wy, new FlexBlock(PixelBlock.PastelBlueBg));
                    }
                }
                else
                {
                    // Dip: fill it up to the target.
                    for (int wy = target + 1; wy <= current; wy++)
                    {
                        context.PlaceBlock(WorldLayer.Foreground, col, wy, new FlexBlock(PixelBlock.BrickBrown));
                        context.PlaceBlock(WorldLayer.Background, col, wy, new FlexBlock(PixelBlock.BrickBrownBg));
                    }

                    // Remove foliage that now sits inside the ground.
                    context.PlaceBlock(WorldLayer.Foreground, col, target - 1, new FlexBlock(PixelBlock.Empty));
                }

                context.PlaceBlock(WorldLayer.Foreground, col, target, new FlexBlock(PixelBlock.GrassBrickMiddle));
                context.PlaceBlock(WorldLayer.Background, col, target, new FlexBlock(PixelBlock.GardenGrassBg));
                context.TerrainHeight[col] = target;
            }
        }
    }

    /// <summary>
    /// Clears everything above the platform, including trees and foliage that grew there.
    /// </summary>
    private static void ClearArea(WorldContext context, int x, int y)
    {
        for (int dx = -HalfSize - 1; dx <= HalfSize + 1; dx++)
        {
            for (int dy = 1; dy <= ClearHeight; dy++)
            {
                context.PlaceBlock(WorldLayer.Foreground, x + dx, y - dy, new FlexBlock(PixelBlock.Empty));
                context.PlaceBlock(WorldLayer.Background, x + dx, y - dy, new FlexBlock(PixelBlock.PastelBlueBg));
            }
        }
    }

    /// <summary>
    /// Fills any gap under the platform down to solid ground so it never floats.
    /// The top row is decorative stone, the rest is regular dirt.
    /// </summary>
    private static void BuildFoundation(WorldContext context, int x, int y)
    {
        for (int dx = -HalfSize; dx <= HalfSize; dx++)
        {
            var col = x + dx;

            // A row of cobblestone right under the floor.
            context.PlaceBlock(WorldLayer.Background, col, y + 1, new FlexBlock(PixelBlock.DungeonCobblestoneGreyBg));
            context.PlaceBlock(WorldLayer.Foreground, col, y + 1, new FlexBlock(PixelBlock.DungeonCobblestoneGrey));

            for (int wy = y + 2; wy <= y + MaxFoundationDepth; wy++)
            {
                if (context.IsSolidBlock(col, wy)) break;

                context.PlaceBlock(WorldLayer.Background, col, wy, new FlexBlock(PixelBlock.BrickBrownBg));
                context.PlaceBlock(WorldLayer.Foreground, col, wy, new FlexBlock(PixelBlock.BrickBrown));
            }

            if (col >= 0 && col < context.Width)
            {
                context.TerrainHeight[col] = y;
            }
        }
    }

    /// <summary>
    /// The pavilion itself is drawn in the background so it never blocks players walking off the platform.
    /// </summary>
    private static void BuildBackWall(WorldContext context, int x, int y, Theme theme)
    {
        // Wall: marble with gold columns on the sides and a gold niche behind the spawn.
        for (int dx = -HalfSize + 1; dx <= HalfSize - 1; dx++)
        {
            for (int dy = 1; dy <= 5; dy++)
            {
                var block = PixelBlock.MarbleGrayBg;
                if (Math.Abs(dx) == HalfSize - 1)
                {
                    block = PixelBlock.BeveledYellowBg;
                }
                else if (Math.Abs(dx) <= 1 && dy <= 4)
                {
                    block = PixelBlock.GildedGoldChiseledBg;
                }

                context.PlaceBlock(WorldLayer.Background, x + dx, y - dy, new FlexBlock(block));
            }
        }

        // Pitched roof, getting narrower towards the top.
        for (int row = 0; row <= HalfSize / 2; row++)
        {
            var halfWidth = HalfSize - row * 2;
            for (int dx = -halfWidth; dx <= halfWidth; dx++)
            {
                context.PlaceBlock(WorldLayer.Background, x + dx, y - 6 - row, new FlexBlock(theme.Roof));
            }
        }
    }

    /// <summary>
    /// The floor, the raised dais the spawn sits on, and the spawn itself. These can't be dug.
    /// </summary>
    private static void BuildFloor(WorldContext context, int x, int y)
    {
        for (int dx = -HalfSize; dx <= HalfSize; dx++)
        {
            var block = Math.Abs(dx) switch
            {
                HalfSize => PixelBlock.BeveledYellow,
                <= 1 => PixelBlock.GildedGoldTile,
                _ => PixelBlock.MarbleGray,
            };

            PlaceFixed(context, x + dx, y, block);
        }

        // Dais with half-block steps on either side.
        for (int dx = -1; dx <= 1; dx++)
        {
            PlaceFixed(context, x + dx, y - 1, PixelBlock.BeveledYellow);
        }

        PlaceFixed(context, x - 2, y - 1, PixelBlock.HalfblocksYellowBottom);
        PlaceFixed(context, x + 2, y - 1, PixelBlock.HalfblocksYellowBottom);

        PlaceFixed(context, x, y - 2, PixelBlock.ToolSpawnLobby);
    }

    /// <summary>
    /// Torches, banners, lanterns, flowers and a one-way eave players can jump up through.
    /// </summary>
    private static void BuildDecorations(WorldContext context, int x, int y, Theme theme)
    {
        // Eave along the top of the wall.
        for (int dx = -HalfSize; dx <= HalfSize; dx++)
        {
            PlaceFixed(context, x + dx, y - 5, PixelBlock.GildedGoldMantleOnewayTop);
        }

        foreach (var side in new[] { -1, 1 })
        {
            PlaceFixed(context, x + side * HalfSize, y - 1, theme.Flower);
            PlaceFixed(context, x + side * (HalfSize - 1), y - 4, PixelBlock.HauntedLanternOn);
            PlaceFixed(context, x + side * (HalfSize - 2), y - 2, theme.Torch);
            PlaceFixed(context, x + side * (HalfSize - 3), y - 4, theme.Banner);
        }

        // Lantern above the spawn.
        PlaceFixed(context, x, y - 4, PixelBlock.HauntedLanternOn);
    }

    /// <summary>
    /// Places a foreground block that players can't dig away.
    /// Place backgrounds first: the undiggable flag is per cell, and any later placement resets it.
    /// </summary>
    private static void PlaceFixed(WorldContext context, int x, int y, PixelBlock block)
    {
        context.PlaceBlock(WorldLayer.Foreground, x, y, new FlexBlock(block), true);
    }

    /// <summary>
    /// Re-applies the left/right grass pieces after the terrain around the spawn changed.
    /// </summary>
    private static void FixGrassEdges(WorldContext context, int fromX, int toX)
    {
        for (int col = Math.Max(1, fromX); col <= Math.Min(context.Width - 2, toX); col++)
        {
            var y = context.TerrainHeight[col];
            var current = context.Data.Blocks[(int)WorldLayer.Foreground, col, y].Block;
            if (current is not (PixelBlock.GrassBrickMiddle or PixelBlock.GrassBrickLeft or PixelBlock.GrassBrickRight))
            {
                continue;
            }

            var leftOpen = context.TerrainHeight[col - 1] > y;
            var rightOpen = context.TerrainHeight[col + 1] > y;

            var piece = PixelBlock.GrassBrickMiddle;
            if (leftOpen != rightOpen)
            {
                piece = leftOpen ? PixelBlock.GrassBrickLeft : PixelBlock.GrassBrickRight;
            }

            context.Data.Blocks[(int)WorldLayer.Foreground, col, y] = new FlexBlock(piece);
        }
    }
}
