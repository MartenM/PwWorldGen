using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.CaveGame;

public abstract class LiquidSimulationSimulationBase
{
    private readonly bool[,] _reserved;

    private static readonly FlexBlock EmptyBlock = new(PixelBlock.Empty);
    private FlexBlock _simulationBlock;
    private PixelBlock SimulationBlockType => _simulationBlock.Block;

    private readonly CaveGameWorld _world;
    private Random _rnd = new Random();
    
    private int _totalTicks = 0;
    public int? SkipTicks { get; protected set; }

    public LiquidSimulationSimulationBase(CaveGameWorld world, FlexBlock simulationBlock)
    {
        _world = world;
        _simulationBlock = simulationBlock;
        _reserved = new bool[world.VirtualWorldData.Width, world.VirtualWorldData.Height];
    }
    
    public void SimulateTick()
    {
        Array.Clear(_reserved, 0, _reserved.Length);

        _totalTicks++;
        if (SkipTicks.HasValue)
        {
            if (_totalTicks % SkipTicks.Value != 0)
            {
                return;
            }
        }
        
        for (int x = 0; x < _world.VirtualWorldData.Width; x++)
        {
            for (int y = _world.VirtualWorldData.Height - 1; y >= 0 ; y--)
            {
                if (_reserved[x, y])
                {
                    continue;
                }
                
                if (_world.VirtualWorldData.Blocks[(int)WorldLayer.Overlay, x, y].Block == SimulationBlockType)
                {
                    ApplySimulationSteps(x, y);
                }
            }
        }
    }

    protected virtual void ApplySimulationSteps(int x, int y)
    {
        // If it can move down, move it down.
        if (UpdateVertically(x, y, +1))
        {
            return;
        }

        if (_rnd.NextDouble() <= 0.5)
        {
            if (UpdateHorizontally(x, y, -1))
            {
                return;
            }
            if (UpdateHorizontally(x, y, 1))
            {
                return;
            }
        }
        else
        {
            if (UpdateHorizontally(x, y, 1))
            {
                return;
            }
            if (UpdateHorizontally(x, y, -1))
            {
                return;
            }
        }
    }

    public bool UpdateVertically(int x, int y, int dy)
    {
        if (CheckVertically(x, y, dy))
        {
            _world.QueueBlockUpdate(WorldLayer.Overlay, x, y, EmptyBlock);
            _world.QueueBlockUpdate(WorldLayer.Overlay, x, y + dy, _simulationBlock);
            return true;
        }

        return false;
    }

    public bool CheckVertically(int x, int y, int dy)
    {
        if (y + dy >= 0 && y + dy < _world.VirtualWorldData.Height)
        {
            if (!_world.VirtualWorldData.IsSolidBlock(x, y + dy) && _world.VirtualWorldData.Blocks[(int) WorldLayer.Overlay, x, y + dy].Block == PixelBlock.Empty)
            {
                return true;
            }
        }

        return false;
    }

    public bool UpdateHorizontally(int x, int y, int dx)
    {
        if (CheckHorizontally(x, y, dx))
        {
            _world.QueueBlockUpdate(WorldLayer.Overlay, x, y, new FlexBlock(PixelBlock.Empty));
            _world.QueueBlockUpdate(WorldLayer.Overlay, x + dx, y, _simulationBlock);

            _reserved[x + dx, y] = true;
            return true;
        }

        return false;
    }

    public bool CheckHorizontally(int x, int y, int dx)
    {
        if (x + dx >= 0 && x + dx < _world.VirtualWorldData.Width)
        {
            if (!_world.VirtualWorldData.IsSolidBlock(x + dx,y) && _world.VirtualWorldData.Blocks[(int) WorldLayer.Overlay, x + dx, y].Block == PixelBlock.Empty)
            {
                return true;
            }
        }

        return false;
    }
}