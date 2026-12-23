using System.Drawing;
using PixelPilot.Client.World.Zones;
using PwWorldGen.App.Services.Generator.Step;

namespace PwWorldGen.App.Services.Generator.Dungeon.Implementations;

public class VinesDungeon : DungeonGenerator
{
    public const string ZoneName = "Vines";

    private const int ZoneHue = 120;

    protected override string DungeonName => "Vines";
    protected override string DungeonStructureFileName => "vines-dungeon";

    protected override bool IsEnabled(WorldContext context) => context.Options.VinesDungeon;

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
            // Stay inside the world when the ground is low. GetStart needs more than 20 rows.
            Height = Math.Max(21, Math.Min(100, context.Height - context.Options.GroundBaseY - 10))
        };
    }

    protected override WorldZone GetZone(WorldContext context)
    {
        var zone = context.GetZone(ZoneName, ZoneHue);
        ConfigureZone(zone.Settings);
        return zone;
    }

    private static void ConfigureZone(Zone settings)
    {
        settings.Lighting = ZoneLightingState.Inherit;

        settings.PlayerLight = ZonePlayerLightState.On;
        settings.PlayerLightRadius = 384;
        settings.PlayerLightStrength = 100;
        settings.PlayerLightColor = Color.FromArgb(0xC8, 0xFF, 0xB0);
    }
}
