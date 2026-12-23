using System.Collections.Concurrent;
using System.Drawing;
using Google.Protobuf;
using Microsoft.Extensions.Logging;
using PixelPilot.Client;
using PixelPilot.Client.Events;
using PixelPilot.Client.Extensions;
using PixelPilot.Client.World;
using PixelPilot.Client.World.Blocks;
using PixelPilot.Client.World.Blocks.Placed;
using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;
using PixelPilot.Client.World.Zones;
using PixelWalker.Networking.Protobuf.WorldPackets;
using PixelPilot.Structures.Extensions;
using PwWorldGen.App.Services;

namespace PwWorldGen.App.CaveGame;

/// <summary>
/// The cave game world.
/// Runs all functionalitiy related to the world the players interact with.
/// </summary>
public class CaveGameWorld
{
    private PixelPilotClient _client;
    private ILogger<CaveGameWorld> _logger;
    
    public WorldData VirtualWorldData {get; private set;}
    
    // Vision related:
    /// <summary>
    /// The discovered blocks.
    /// </summary>
    public bool[,] VisibleBlocks {get; private set;}
    
    public bool[,] FloodFilledBlocks { get; set; }

    /// <summary>
    /// Newly discovered blocks.
    /// </summary>
    private ConcurrentStack<Point> NewlyVisibleBlocks { get; set; } = new();

    private ConcurrentDictionary<WorldBlockPosition, PlacedBlock> _queuedBlockUpdates = new();
    
    public WaterSimulation WaterSimulation { get; private set; }
    public LavaSimulation LavaSimulation { get; private set; }
    public ToxicSimulation ToxicSimulation { get; private set; }

    private PixelWorld _realWorld;
    

    public CaveGameWorld(PixelPilotClient client, PixelWorld realWorld, ILogger<CaveGameWorld> logger)
    {
        _client = client;
        _logger = logger;
        _realWorld = realWorld;
        VisibleBlocks = new bool[0, 0];
        VirtualWorldData = new WorldData(0, 0);
        WaterSimulation = new WaterSimulation(this);
        LavaSimulation = new LavaSimulation(this);
        ToxicSimulation = new ToxicSimulation(this);
    }
    
    public void SetWorldData(WorldData worldData)
    {
        VirtualWorldData = worldData;
        VisibleBlocks = new bool[worldData.Width, worldData.Height];
        FloodFilledBlocks = new bool[worldData.Width, worldData.Height];
        NewlyVisibleBlocks = new();
        WaterSimulation = new WaterSimulation(this);
        LavaSimulation = new LavaSimulation(this);
        ToxicSimulation = new ToxicSimulation(this);
    }

    /// <summary>
    /// Applies the zones buffered by the generator steps: makes sure each exists in the real world and has the generated membership.
    /// Missing zones are created; existing zones keep their settings and only get their area updated.
    /// Zones in the real world that the generated world does not have are deleted, for example the big cavern zone
    /// of the previous round when this world has no cavern. That includes zones made by hand in the world.
    /// </summary>
    public async Task SyncZones(int attempts = 2)
    {
        DeleteZonesNotInWorld();
        
        for (int i = 0; i < attempts; i++)
        {
            foreach (var worldZone in VirtualWorldData.Zones.Values)
            {
                var name = worldZone.Name;
                var targetMembership = worldZone.Membership;
                try
                {
                    var placedZone = _realWorld.GetZones().FirstOrDefault(z => z.Zone.Name == name)
                                     ?? await CreateZone(worldZone);

                    if (placedZone == null)
                    {
                        _logger.LogWarning("Zone {ZoneName} could not be created", name);
                        continue;
                    }

                    UpdateZoneSettings(placedZone, worldZone);

                    var currentMembership = placedZone.Zone.Membership;
                    if (currentMembership.GetLength(0) != targetMembership.GetLength(0) ||
                        currentMembership.GetLength(1) != targetMembership.GetLength(1))
                    {
                        currentMembership = new bool[targetMembership.GetLength(0), targetMembership.GetLength(1)];
                    }

                    var (add, remove) = ZoneMembershipRects.Diff(currentMembership, targetMembership);
                    var edits = remove.Select(r => CreateAreaEdit(placedZone.Id, r, false))
                        .Concat(add.Select(r => CreateAreaEdit(placedZone.Id, r, true)));

                    _client.SendRange(edits);
                }
                catch (Exception e)
                {
                    _logger.LogError(e, "Failed to sync zone {ZoneName}", name);
                }
            }
            
            await _client.WaitForEmptyQueue();
        }
    }

    /// <summary>
    /// Deletes the zones in the real world that the generated world does not have, so they do not keep the
    /// area, lighting and fog they had in the previous round.
    /// </summary>
    private void DeleteZonesNotInWorld()
    {
        var generatedNames = VirtualWorldData.Zones.Values.Select(z => z.Name).ToHashSet();

        foreach (var placedZone in _realWorld.GetZones().Where(z => !generatedNames.Contains(z.Zone.Name)))
        {
            if (placedZone.Zone.Name == "World")
            {
                continue;
            }
            _logger.LogInformation("Deleting zone {ZoneName}: the generated world does not have it", placedZone.Zone.Name);
            _client.Send(new WorldZoneDeleteRequestPacket { Id = placedZone.Id });
        }
    }

    private async Task<IPlacedZone?> CreateZone(WorldZone worldZone)
    {
        var zone = new Zone(worldZone.Settings)
        {
            Name = worldZone.Name,
            Width = worldZone.Width,
            Height = worldZone.Height,
            Membership = worldZone.Membership,
        };

        // Subscribe before sending, so the response cannot be missed.
        var upsertTask = _realWorld.WaitForZoneUpsert(z => z.Name == worldZone.Name, TimeSpan.FromSeconds(5));
        _client.Send(zone.ToUpsertPacket(string.Empty));

        return await upsertTask;
    }

    /// <summary>
    /// Brings the settings of an existing zone in line with the generated ones. Keeps its editor color and area.
    /// </summary>
    private void UpdateZoneSettings(IPlacedZone placedZone, WorldZone worldZone)
    {
        var current = placedZone.Zone;
        var zone = new Zone(worldZone.Settings)
        {
            Name = worldZone.Name,
            Hue = current.Hue,
            Width = current.Width,
            Height = current.Height,
            Membership = current.Membership,
        };

        if (zone.SettingsEqual(current))
        {
            return;
        }

        _client.Send(zone.ToUpsertPacket(placedZone.Id));
    }

    private static IMessage CreateAreaEdit(string zoneId, Rectangle area, bool add)
    {
        return new WorldZoneAreaEditRequestPacket
        {
            ZoneId = zoneId,
            X = area.X,
            Y = area.Y,
            Width = area.Width,
            Height = area.Height,
            Add = add,
        };
    }

    public void QueueBlockUpdate(WorldLayer layer, int x, int y, IPixelBlock block)
    {
        VirtualWorldData.Blocks[(int) layer, x, y] = block;

        if (VisibleBlocks[x, y])
        {
            // Place it
            var position = new WorldBlockPosition()
            {
                Layer = layer,
                X = x,
                Y = y,
            };
            
            _queuedBlockUpdates[position] = new PlacedBlock(x, y, layer, block);
        }
    }
    
    public void SendQueuedBlockUpdates()
    {
        // Atomically replace the queue
        var current =
            Interlocked.Exchange(
                ref _queuedBlockUpdates,
                new ConcurrentDictionary<WorldBlockPosition, PlacedBlock>());

        if (current.IsEmpty)
            return;

        var updates = current.Values.ToChunkedPackets();

        _client.SendRange(updates);
    }
    
     public void DiscoverTile(int x, int y)
    {
        if (x < 0 || x >= VirtualWorldData.Width) return;
        if (y < 0 || y >= VirtualWorldData.Height) return;
        
        // Don't resend blocks. Already discovered.
        if (VisibleBlocks[x, y]) return;
        
        VisibleBlocks[x, y] = true;
        NewlyVisibleBlocks.Push(new Point(x, y));
    }
    
    public void DiscoverTile(Point tileLocation)
    {
       DiscoverTile(tileLocation.X, tileLocation.Y);
    }

    public void Reconstruct()
    {
        var blocks = new List<IPlacedBlock>();
        for (int x = 0; x < VirtualWorldData.Width; x++)
        {
            for (int y = 0; y < VirtualWorldData.Height; y++)
            {
                if (VisibleBlocks[x, y] == false)
                {
                    blocks.Add(new PlacedBlock(x, y, WorldLayer.Foreground, new FlexBlock(PixelBlock.GenericBlackTransparent)));
                    blocks.Add(new PlacedBlock(x, y, WorldLayer.Background, new FlexBlock(PixelBlock.Empty)));
                    blocks.Add(new PlacedBlock(x, y, WorldLayer.Overlay, new FlexBlock(PixelBlock.Empty)));
                    continue;
                }
                
                int[] noClearLayer = new []{ (int) WorldLayer.Background, (int) WorldLayer.Overlay };
                foreach (var layer in noClearLayer)
                {
                    var block = VirtualWorldData.Blocks[layer, x, y];
                    // if (block.Block == PixelBlock.Empty)
                    // {
                    //     continue;
                    // }
                    
                    blocks.Add(new PlacedBlock(x, y, layer, block));
                }
                
                var foregroundBlock = VirtualWorldData.Blocks[(int) WorldLayer.Foreground, x, y];
                blocks.Add(new PlacedBlock(x, y, WorldLayer.Foreground, foregroundBlock));
            }
        }

        var notPlacedYet = blocks.Where(pb =>
        {
            // Check if block exists already.
            if (_realWorld.BlockAt(pb.Layer, pb.X, pb.Y).Equals(pb.Block))
            {
                return false;
            }

            return true;
        }).ToList();
        
        _client.SendRange(notPlacedYet.ToChunkedPackets());
    }

    public void SendVisibilityBlockUpdate()
    {
        var blocks = new List<IPlacedBlock>();
        while (NewlyVisibleBlocks.Count > 0)
        {
            var popResult = NewlyVisibleBlocks.TryPop(out var point);
            if (!popResult)
            {
                continue;
            }

            var otherLayers = new int[] { (int) WorldLayer.Background, (int) WorldLayer.Overlay };
            foreach (var layer in otherLayers)
            {
                // Place other blocks if not air.
                var block = VirtualWorldData.Blocks[layer, point.X, point.Y];
                if (block.Block == PixelBlock.Empty) continue;
                
                blocks.Add(new PlacedBlock(point.X, point.Y, layer, block));
            }
            blocks.Add(new PlacedBlock(point.X, point.Y, WorldLayer.Foreground, VirtualWorldData.Blocks[(int) WorldLayer.Foreground, point.X, point.Y]));
        }
        
        _client.SendRange(blocks.ToChunkedPackets());
    }

    public void FloodDiscovery(Point tilePosition)
    {
        FloodDiscovery(tilePosition.X, tilePosition.Y);
    }

    public void FloodDiscovery(int x, int y)
    {
        if (x < 0 || x >= VirtualWorldData.Width) return;
        if (y < 0 || y >= VirtualWorldData.Height) return;
        
        Stack<Point> toCheck = new Stack<Point>();
        Stack<Point> edgeDiscovery = new Stack<Point>();
        var totalFlooded = 0;
        
        toCheck.Push(new Point(x, y));
        edgeDiscovery.Push(new Point(x, y));
        
        while (toCheck.Count > 0)
        {
            var point = toCheck.Pop();

            // Don't do anything with tiles we have already discovered.
            if (FloodFilledBlocks[point.X, point.Y]) continue;
            FloodFilledBlocks[point.X, point.Y] = true;
            
            DiscoverTile(point.X, point.Y);
            totalFlooded++;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    // Ensure we stay inside the world.
                    if (point.X + dx < 0 || point.X + dx >= VirtualWorldData.Width) continue;
                    if (point.Y + dy < 0 || point.Y + dy >= VirtualWorldData.Height) continue;
                    
                    // Block already discovered. Don't do anything.
                    if (VisibleBlocks[point.X + dx, point.Y + dy]) continue;
                    
                    // If it's empty add it such that we can traferse
                    if (!VirtualWorldData.IsSolidBlock(point.X + dx, point.Y + dy))
                    {
                        toCheck.Push(new Point(point.X + dx, point.Y + dy));
                    }
                    else
                    {
                        // Just discover the tile (edges) but don't check it's neighbours.
                        edgeDiscovery.Push(new Point(point.X + dx, point.Y + dy));
                    }
                }
            }
        }

        while (edgeDiscovery.Count > 0)
        {
            var point = edgeDiscovery.Pop();
            CubicDiscovery(point.X, point.Y, 3);
        }
    }

    public void CubicDiscovery(int x, int y, int size)
    {
        DiscoverTile(x, y);
        
        for (int dx = -1 * (size / 2); dx <= (size / 2); dx++)
        {
            for (int dy = -1 * (size / 2); dy <= (size / 2); dy++)
            {
                // Ensure we stay inside the world.
                if (x + dx < 0 || x + dx >= VirtualWorldData.Width) continue;
                if (y + dy < 0 || y + dy >= VirtualWorldData.Height) continue;
                
                // Just discover the tile (edges) but don't check it's neighbours.
                DiscoverTile(x + dx, y + dy);
            }
        }
    }

    public void FloodFromSpawn()
    {
        for (int x = 0; x < VirtualWorldData.Width; x++)
        {
            for (int y = 0; y < VirtualWorldData.Height; y++)
            {
                if (VirtualWorldData.Blocks[(int)WorldLayer.Foreground, x, y].Block == PixelBlock.ToolSpawnLobby)
                {
                    FloodDiscovery(x, y - 1);
                    break;
                }
            }
        }
    }
    
    public bool CanDigBlock(IPixelBlock block)
    {
        switch (block.Block)
        {
            case PixelBlock.ToolPortalWorldSpawn:
            case PixelBlock.BeveledYellow:
            case PixelBlock.ToolSpawnLobby:
            case PixelBlock.GravityDot:
                return false;
            default:
                return true;
        }
    }

    public void DiscoverAll()
    {
        for (int x = 0; x < VirtualWorldData.Width; x++)
        {
            for (int y = 0; y < VirtualWorldData.Height; y++)
            {
                DiscoverTile(x, y);
            }
        }
    }

    /// <summary>
    /// Marks the whole world as discovered without queueing the tiles to be sent.
    /// Call before <see cref="Reconstruct"/>, which then places everything.
    /// </summary>
    public void RevealAll()
    {
        for (int x = 0; x < VirtualWorldData.Width; x++)
        {
            for (int y = 0; y < VirtualWorldData.Height; y++)
            {
                VisibleBlocks[x, y] = true;
            }
        }
    }

    public void Simulate()
    {
        WaterSimulation.SimulateTick();
        LavaSimulation.SimulateTick();
        ToxicSimulation.SimulateTick();
    }

    public void HandleBlockPlaced(BlocksPlacedEvent blocksEvent)
    {
        foreach (var position in blocksEvent.Positions)
        {
            VirtualWorldData.Blocks[(int) blocksEvent.Layer, position.X, position.Y] = blocksEvent.NewBlock;
        }
    }
}