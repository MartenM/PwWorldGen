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
}