using System.Drawing;
using PwWorldGen.App.Services.Generator.Step;

namespace PwWorldGen.App.Services.Generator.Dungeon.Implementations;

public class VinesDungeon : DungeonGenerator
{
    protected override string DungeonName => "Vines";
    protected override string DungeonStructureFileName => "vines-dungeon";

    public VinesDungeon()
    {
        MaxRooms = 25;
    }
    
    public override PwBoundingBox GetBounds(WorldContext context)
    {
        return new PwBoundingBox
        {
            Point = new Point(0, context.Options.GroundBaseY),
            Width = context.Width,
            Height = 100
        };
    }
}