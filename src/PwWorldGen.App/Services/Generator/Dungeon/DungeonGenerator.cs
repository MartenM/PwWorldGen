using System.Drawing;
using PixelPilot.Client.World.Blocks.Placed;
using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;
using PixelPilot.Structures;
using PixelPilot.Structures.Converters;
using PwWorldGen.App.Services.Generator.Step;

namespace PwWorldGen.App.Services.Generator.Dungeon;

public abstract class DungeonGenerator : IWorldGeneratorStep
{
    public string StepName => $"Dungeon {DungeonName}";

    protected abstract string DungeonName { get; }
    protected abstract string DungeonStructureFileName { get; }

    protected int MaxRooms { get; set; } = 50;

    private string DungeonStructurePath =>
        Path.Combine(AppContext.BaseDirectory, "Data", "Dungeons", $"{DungeonStructureFileName}.json");

    public void Apply(WorldContext context)
    {
        if (!IsEnabled(context)) return;

        GenerateDungeon(context);
    }

    /// <summary>
    /// Whether this dungeon is generated for the given world, usually read from its <see cref="WorldGeneratorOptions"/>.
    /// </summary>
    protected virtual bool IsEnabled(WorldContext context) => true;

    public abstract PwBoundingBox GetBounds(WorldContext context);

    /// <summary>
    /// The zone the rooms of this dungeon are put in, or null to leave them in whatever zone they are in.
    /// Called once per generation, before any room is placed.
    /// </summary>
    protected virtual WorldZone? GetZone(WorldContext context) => null;

    /// <summary>The start room is kept at least this far from the edges of <see cref="GetBounds"/>.</summary>
    private const int StartPadding = 10;

    public virtual Point GetStart(WorldContext context)
    {
        var bounds = GetBounds(context);

        var virtualPadding = StartPadding;

        var x = bounds.TopLeftX + context.Rnd.Next(bounds.Width - virtualPadding * 2) + virtualPadding;
        var y = bounds.TopLeftY + context.Rnd.Next(bounds.Height - virtualPadding * 2) + virtualPadding;
        
        return new Point(x, y);
    }

    public void GenerateDungeon(WorldContext context)
    {
        // Not enough room for the dungeon, for example when the ground is very low.
        var bounds = GetBounds(context);
        if (bounds.Width <= StartPadding * 2 || bounds.Height <= StartPadding * 2) return;

        var dungeonParts = LoadDungeonParts(context);

        var start = GetStart(context);
        
        PlaceDungeon(context, start.X, start.Y, (int) (MaxRooms * context.Options.DungeonRoomsCountModifiers), dungeonParts);
    }

    private List<DungeonPart> LoadDungeonParts(WorldContext context)
    {
        var structureJson = File.ReadAllText(DungeonStructurePath);
        var structure = PilotSaveSerializer.Deserialize(structureJson);

        var blocks = structure.Blocks;

        var dungeonParts = blocks
            .Where(b => b.Block.Block == PixelBlock.SignNormal)
            .Select(b => TryExtractDungeonPart(b, blocks))
            .Where(p => p is not null)
            .Cast<DungeonPart>()
            .ToList();
        
        return dungeonParts;
    }

    private static Dictionary<string, string> ParseKeyValues(string text)
    {
        return text.Split('\n')
            .Select(line => line.Split(':', 2))
            .Where(parts => parts.Length == 2)
            .ToDictionary(parts => parts[0].Trim(), parts => parts[1].Trim());
    }

    private static DungeonPart? TryExtractDungeonPart(IPlacedBlock sign, List<IPlacedBlock> allBlocks)
    {
        if (sign.Block is not FlexBlock flexBlock ||
            !flexBlock.Fields.TryGetValue("text", out var raw) ||
            raw is not string text ||
            !text.Contains("id:"))
        {
            return null;
        }

        var keyValues = ParseKeyValues(text);

        var id = keyValues["id"];
        var height = int.Parse(keyValues["h"]);
        var width = int.Parse(keyValues["w"]);

        var startX = sign.X;
        var startY = sign.Y;
        var endX = startX + width + 1;
        var endY = startY + height + 1;

        var region = allBlocks
            .Where(b => b.X >= startX && b.X <= endX && b.Y >= startY && b.Y <= endY)
            .ToList();

        var blocks = new List<IPlacedBlock>();
        var extensions = new List<DungeonPart.StructureExtensionPoint>();

        foreach (var b in region)
        {
            if (b.Block.Block != PixelBlock.SignNormal)
            {
                blocks.Add(new PlacedBlock(
                    b.X - startX - 1,
                    b.Y - startY - 1,
                    b.Layer,
                    b.Block));
                continue;
            }

            if (b.Block is not FlexBlock fb ||
                !fb.Fields.TryGetValue("text", out var rawText) ||
                rawText is not string signText)
            {
                continue;
            }

            if (!signText.StartsWith("extends:"))
                continue;

            var lines = signText.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                                .Skip(1)
                                .ToList();

            var extList = lines
                .Select(line =>
                {
                    var split = line.Split(" ");
                    if (split.Length == 1)
                    {
                        return new DungeonPart.StructureExtension(line, 1);
                    }
                    
                    return  new DungeonPart.StructureExtension(split[0], int.Parse(split[1]));
                })
                .ToList();

            var localPoint = new Point(b.X - startX, b.Y - startY);

            var direction = ResolveDirection(b, startX, startY, width, height);

            localPoint = direction switch
            {
                DungeonPart.ExtensionDirection.Left => new Point(localPoint.X + 1, localPoint.Y),
                DungeonPart.ExtensionDirection.Up => new Point(localPoint.X, localPoint.Y + 1),
                _ => localPoint
            };

            extensions.Add(new DungeonPart.StructureExtensionPoint(localPoint, extList, direction));
        }

        if (extensions.Count == 0)
            throw new Exception($"No extension points found for dungeon part '{id}'.");

        return new DungeonPart(id, new Structure(width, height, new(), false, blocks, new()), extensions);
    }

    private static DungeonPart.ExtensionDirection ResolveDirection(
        IPlacedBlock b,
        int startX,
        int startY,
        int width,
        int height)
    {
        if (b.X <= startX) return DungeonPart.ExtensionDirection.Left;
        if (b.X >= startX + width) return DungeonPart.ExtensionDirection.Right;
        if (b.Y <= startY) return DungeonPart.ExtensionDirection.Up;
        if (b.Y >= startY + height) return DungeonPart.ExtensionDirection.Down;

        throw new InvalidOperationException("Extension sign is not on structure boundary.");
    }

    private record OpenConnection(
        string OriginDungeonPartId,
        Point WorldPoint,
        DungeonPart.StructureExtensionPoint ExtensionPoint);

    private void PlaceDungeon(
        WorldContext context,
        int startX,
        int startY,
        int maxRooms,
        List<DungeonPart> dungeonParts)
    {
        var occupied = new HashSet<(int x, int y, int layer)>();

        var bounds = GetBounds(context);
        var zone = GetZone(context);
        var otherZones = zone == null
            ? new List<WorldZone>()
            : context.Data.Zones.Values.Where(z => z != zone).ToList();

        bool CanPlace(int offsetX, int offsetY, Structure structure)
        {
            foreach (var b in structure.BlocksWithEmpty)
            {
                var wx = b.X + offsetX;
                var wy = b.Y + offsetY;
                var layer = b.Layer;

                if (wx < 0 || wx >= context.Width || wy < 0 || wy >= context.Height)
                {
                    return false;
                }

                if (!bounds.IsInBox(wx, wy))
                {
                    return false;
                }

                if (occupied.Contains((wx, wy, layer)))
                {
                    return false;
                }
                   
            }

            return true;
        }

        void CommitPlacement(int offsetX, int offsetY, Structure structure)
        {
            context.PlaceStructure(structure, offsetX, offsetY);
            foreach (var b in structure.BlocksWithEmpty)
            {
                var wx = b.X + offsetX;
                var wy = b.Y + offsetY;
                occupied.Add((wx, wy, b.Layer));

                if (zone == null) continue;

                // Keep cells in only one zone, so the dungeon settings are not mixed with those around it.
                zone.Add(wx, wy);
                foreach (var other in otherZones) other.Remove(wx, wy);
            }
        }

        var startRoom = dungeonParts[context.Rnd.Next(dungeonParts.Count)];
        

        // The start room does not fit, for example when the bounds are small: leave the dungeon out.
        if (!CanPlace(startX, startY, startRoom.SubStructure))
            return;

        CommitPlacement(startX, startY, startRoom.SubStructure);

        var queue = new Queue<OpenConnection>();
        var attempts = 0;

        foreach (var ext in startRoom.Extensions)
        {
            queue.Enqueue(new OpenConnection(
                startRoom.Id,
                new Point(startX + ext.Point.X, startY + ext.Point.Y),
                ext));
        }

        while (queue.Count > 0 && attempts < maxRooms)
        {
            var current = queue.Dequeue();

            if (current.ExtensionPoint.Extensions.Count == 0)
                continue;

            var chosenExtension = current.ExtensionPoint.GetRandomExtension(context.Rnd);

            var nextPart = dungeonParts.First(p => p.Id == chosenExtension.Id);

            var match = nextPart.Extensions.FirstOrDefault(e =>
                e.Direction == current.ExtensionPoint.Direction.Revert());

            if (match is null)
                continue;

            var baseX = current.WorldPoint.X - match.Point.X;
            var baseY = current.WorldPoint.Y - match.Point.Y;

            if (!CanPlace(baseX, baseY, nextPart.SubStructure))
                continue;

            CommitPlacement(baseX, baseY, nextPart.SubStructure);

            attempts++;
            
            foreach (var ext in nextPart.Extensions)
            {
                if (ext.Point == match.Point)
                    continue;

                queue.Enqueue(new OpenConnection(
                    nextPart.Id,
                    new Point(baseX + ext.Point.X, baseY + ext.Point.Y),
                    ext));
            }
        }
    }
}