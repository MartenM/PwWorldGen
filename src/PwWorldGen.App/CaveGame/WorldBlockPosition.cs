using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.CaveGame;

public record WorldBlockPosition
{
    public WorldLayer Layer { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
}