namespace PwWorldGen.App.Services;

public class WorldGeneratorOptions
{
    public required int GroundBaseY { get; set; }

    public double GroundMaxVariationModifier { get; set; } = 1.0;
    public double GroundFreqModifier { get; set; } = 1.0;
    
    public required int TreasureAmount { get; set; }

    public double DungeonRoomsCountModifiers { get; set; } = 20.0;

    public double HugeTreeSpawnModifier { get; set; } = 1.0;

    public double LiquidPoolCountModifier { get; set; } = 1.0;

    public double OreVeinCountModifier { get; set; } = 1.0;

    /// <summary>
    /// Scales the size of the big caverns (one or two per world).
    /// </summary>
    public double BigCavernSizeModifier { get; set; } = 1.0;

    /// <summary>
    /// Minimum underground light brightness (0-100). The light color is an overlay:
    /// 100 = white (no darkness), 0 = black (fully dark).
    /// </summary>
    public int LightMinBrightness { get; set; } = 60;

    /// <summary>
    /// Maximum underground light brightness (0-100). A random value between min and max is picked per world.
    /// </summary>
    public int LightMaxBrightness { get; set; } = 85;
}