namespace PwWorldGen.App.Services;

public class WorldGeneratorOptions
{
    public required int GroundBaseY { get; set; }
    
    public required int TreasureAmount { get; set; }

    public required double DungeonRoomsCountModifiers { get; set; } = 1.0;
}