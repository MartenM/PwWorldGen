using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.CaveGame;

public class ToxicSimulation : LiquidSimulationSimulationBase
{
    public ToxicSimulation(CaveGameWorld world) : base(world, new FlexBlock(PixelBlock.LiquidWaste))
    {
        SkipTicks = 2;
    }
}