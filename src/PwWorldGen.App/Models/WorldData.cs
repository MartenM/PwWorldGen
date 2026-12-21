using PixelPilot.Client.World.Blocks;
using PixelPilot.Client.World.Blocks.Placed;
using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;
using PwWorldGen.App.Extensions;

namespace PwWorldGen.App.Services;

public class WorldData
{
    public WorldData(int width, int height)
    {
        Blocks = new IPixelBlock[3,width,height];
        InvisibleBlocks = new bool[width,height];
        Array.Clear(InvisibleBlocks, 0, InvisibleBlocks.Length);

        var airBlock = new FlexBlock(PixelBlock.Empty);
        for (int layer = 0; layer < 3; layer++)
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Blocks[layer, x, y] = airBlock;
                }
            }
        }
        
        Height = height;
        Width = width;
    }

    public IPixelBlock[,,] Blocks { get; private set; }
    
    public bool[,] InvisibleBlocks { get; private set; }

    /// <summary>
    /// Zones produced by the generator steps, by name.
    /// </summary>
    public Dictionary<string, WorldZone> Zones { get; } = new();

    public int Width { get; private set; }
    public int Height { get; private set; }

    public void SetBlock(WorldLayer layer, int x, int y, IPixelBlock block, bool invisible = false)
    {
        Blocks[(int)layer, x, y] = block;
        InvisibleBlocks[x, y] = invisible;
    }
    
    public void SetBlock(int layer, int x, int y, IPixelBlock block, bool invisible = false)
    {
        Blocks[layer, x, y] = block;
        InvisibleBlocks[x, y] = invisible;
    }
    
    public bool IsSolidBlock(int x, int y)
    {
        var block = Blocks[(int) WorldLayer.Foreground, x, y];
        return block.Block.IsSolid();
    }
    
    public bool IsInvisibleBlock(int x, int y)
    {
        return InvisibleBlocks[x, y];
    }
}