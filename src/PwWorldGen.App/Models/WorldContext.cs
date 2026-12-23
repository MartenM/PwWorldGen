using PixelPilot.Client.World.Blocks;
using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;
using PixelPilot.Structures;
using PwWorldGen.App.Extensions;

namespace PwWorldGen.App.Services;

public class WorldContext
{
    public WorldContext(int width, int height, int seed, WorldGeneratorOptions options)
    {
        Height = height;
        Width = width;
        Seed = seed;
        Options = options;

        Rnd = new Random(seed);
        Data = new WorldData(width, height);
        TerrainHeight = new int[width];
    }

    public int Height { get; private set; }
    public int Width { get; private set; }
    
    public int Seed { get; private set; }
    public Random Rnd { get; private set; }
    
    public Dictionary<string, object> Metadata { get; } = new();
    
    public WorldGeneratorOptions Options { get; private set; }
    
    public WorldData Data { get; private set; }

    public int[] TerrainHeight { get; private set; }

    public void PlaceBlock(WorldLayer layer, int x, int y, IPixelBlock block, bool invisible = false)
    {
        PlaceBlock((int) layer, x, y, block, invisible);
    }
    
    public void PlaceBlock(int layer, int x, int y, IPixelBlock block, bool invisible = false)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
        {
            return;
        }
        
        Data.SetBlock(layer, x, y, block, invisible);
    }

    /// <summary>
    /// Places a structure. Only clears out blocks that have a background.
    /// </summary>
    /// <param name="structure"></param>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <param name="invisibleBlocks"></param>
    public void PlaceStructure(Structure structure, int x, int y, List<PixelBlock>? invisibleBlocks = null)
    {
        var blocks = structure.Blocks;
        
        var shouldClear = blocks.Where(b => b.Layer == (int) WorldLayer.Background);
        foreach (var clearBlock in shouldClear)
        {
            PlaceBlock(WorldLayer.Foreground, clearBlock.X + x, clearBlock.Y + y, new FlexBlock(PixelBlock.Empty));
        }
            
        foreach (var block in blocks)
        {
            PlaceBlock(block.Layer, block.X + x, block.Y + y, block.Block, invisibleBlocks?.Contains(block.Block.Block) ?? false);
        }
    }

    /// <summary>
    /// Gets a zone by name, creating it if no step has added it yet.
    /// </summary>
    /// <param name="name">Name of the zone, which is also how it is matched with zones in the real world.</param>
    /// <param name="hue">Editor color, used only when the zone is created.</param>
    public WorldZone GetZone(string name, int hue = 0)
    {
        if (!Data.Zones.TryGetValue(name, out var zone))
        {
            zone = new WorldZone(name, Data.Width, Data.Height, hue);
            Data.Zones[name] = zone;
        }

        return zone;
    }

    public bool IsSolidBlock(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
        {
            return true;
        }
        
        var block = Data.Blocks[(int)WorldLayer.Foreground, x, y];
        if (block == null)
        {
            return false;
        }

        return block.Block.IsSolid();
    }

    public FastNoiseLite CreateNoise()
    {
        var noise = new FastNoiseLite();
        noise.SetSeed(Seed);

        return noise;
    }
}