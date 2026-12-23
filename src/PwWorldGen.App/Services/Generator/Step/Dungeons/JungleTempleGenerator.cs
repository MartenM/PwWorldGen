using System.Drawing;

namespace PwWorldGen.App.Services.Generator.Dungeon.Implementations;

public class JungleTempleGenerator : DungeonGenerator
{
    protected override string DungeonName => "Jungle Temple";
    protected override string DungeonStructureFileName => "jungle-dungeon-3";

    protected override bool IsEnabled(WorldContext context) => context.Options.JungleTemple;
    
    public override PwBoundingBox GetBounds(WorldContext context)
    {
        return new PwBoundingBox
        {
            Point = new Point(0, context.Height - 100),
            Width = context.Width,
            Height = 100
        };
    }
}