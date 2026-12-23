using System.Drawing;

namespace PwWorldGen.App.Services.Generator.Dungeon.Implementations;

public class JungleTempleGenerator : DungeonGenerator
{
    protected override string DungeonName => "Jungle Temple";
    protected override string DungeonStructureFileName => "jungle-dungeon-3";

    protected override bool IsEnabled(WorldContext context) => context.Options.JungleTemple;
    
    public override PwBoundingBox GetBounds(WorldContext context)
    {
        // The bottom 100 rows, but never above the deepest point of the terrain, so no room ends up in the sky
        // when the ground is low.
        var top = Math.Max(context.Height - 100, context.TerrainHeight.Max() + 5);

        return new PwBoundingBox
        {
            Point = new Point(0, top),
            Width = context.Width,
            Height = context.Height - top
        };
    }
}