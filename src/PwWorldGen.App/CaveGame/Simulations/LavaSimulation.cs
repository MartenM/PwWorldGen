using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.CaveGame;

public class LavaSimulation : LiquidSimulationSimulationBase
{
    public LavaSimulation(CaveGameWorld world) : base(world, new FlexBlock(PixelBlock.LiquidLava))
    {
        SkipTicks = 4;
    }
}