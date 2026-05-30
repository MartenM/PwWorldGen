using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.CaveGame;

public class WaterSimulation : LiquidSimulationSimulationBase
{
    public WaterSimulation(CaveGameWorld world) : base(world, new FlexBlock(PixelBlock.LiquidWater))
    {
        
    }
}