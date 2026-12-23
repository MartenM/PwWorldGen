using System.Drawing;
using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;
using PixelPilot.Client.World.Zones;

namespace PwWorldGen.App.Services.Generator.Step;

/// <summary>
/// Carves one or two very large chambers underground with cellular automata.
/// Each cavern gets its own theme and its own zone (see <see cref="ZoneName"/>) with matching lighting and fog.
/// </summary>
public class BigCavernStep : IWorldGeneratorStep
{
    public const string ZoneNamePrefix = "Big Cavern";

    /// <summary>The zone of the caverns with the given theme.</summary>
    public static string ZoneName(string themeName) => $"{ZoneNamePrefix} ({themeName})";

    /// <summary>Rows kept solid below the deepest terrain point.</summary>
    private const int TopMargin = 15;

    /// <summary>Rows kept clear above the bottom of the world, where the caves turn into lava.</summary>
    private const int BottomMargin = 35;

    /// <summary>How far around the open cells the zone reaches, so the walls get the cavern lighting too.</summary>
    private const int ZonePadding = 3;

    private const int SmoothIterations = 5;

    /// <summary>The first iterations also open up walls far from any other wall, which leaves pillars instead of one big hole.</summary>
    private const int PillarIterations = 2;

    /// <summary>Open cells per torch, roughly.</summary>
    private const int CellsPerTorch = 220;

    /// <summary>Torches are kept at least this far apart.</summary>
    private const int TorchSpacing = 9;

    /// <summary>Open cells per mineral cluster, roughly.</summary>
    private const int CellsPerMineralCluster = 300;

    /// <summary>Open cells per mineral vein, roughly. Veins run through the rock around the cavern.</summary>
    private const int CellsPerMineralVein = 200;

    /// <summary>Chance that a floor cell right next to minerals grows a crystal.</summary>
    private const double CrystalChance = 0.3;

    /// <summary>
    /// The look of a cavern: light and fog tint, with torches, minerals and crystals of the same color.
    /// </summary>
    private record Theme(string Name, Color Tint, PixelBlock Torch, PixelBlock[] Minerals, PixelBlock Crystal);

    /// <summary>
    /// One theme is picked per cavern, a different one for each cavern while there are themes left.
    /// Minerals are picked from the list at random, so a color listed twice
    /// is the main one and its neighbours on the color wheel are accents.
    /// </summary>
    private static readonly Theme[] Themes =
    {
        new("Deep blue", Color.FromArgb(0x6A, 0x8C, 0xD8), PixelBlock.DungeonTorchBlue,
            new[] { PixelBlock.MineralsBlue, PixelBlock.MineralsBlue, PixelBlock.MineralsCyan, PixelBlock.MineralsPurple }, PixelBlock.MineCrystalBlue),
        new("Teal", Color.FromArgb(0x5C, 0xC4, 0xB0), PixelBlock.DungeonTorchGreen,
            new[] { PixelBlock.MineralsCyan, PixelBlock.MineralsCyan, PixelBlock.MineralsGreen, PixelBlock.MineralsBlue }, PixelBlock.MineCrystalCyan),
        new("Violet", Color.FromArgb(0x9A, 0x72, 0xD0), PixelBlock.DungeonTorchPurple,
            new[] { PixelBlock.MineralsPurple, PixelBlock.MineralsPurple, PixelBlock.MineralsMagenta, PixelBlock.MineralsBlue }, PixelBlock.MineCrystalPurple),
        new("Moss green", Color.FromArgb(0x8F, 0xC8, 0x6A), PixelBlock.DungeonTorchGreen,
            new[] { PixelBlock.MineralsGreen, PixelBlock.MineralsGreen, PixelBlock.MineralsYellow, PixelBlock.MineralsCyan }, PixelBlock.MineCrystalGreen),
        new("Ember", Color.FromArgb(0xD0, 0x8A, 0x5A), PixelBlock.DungeonTorchRed,
            new[] { PixelBlock.MineralsOrange, PixelBlock.MineralsOrange, PixelBlock.MineralsRed, PixelBlock.MineralsYellow }, PixelBlock.MineCrystalRed),
    };

    public string StepName => "Big Caverns";

    public void Apply(WorldContext context)
    {
        var top = context.TerrainHeight.Max() + TopMargin;
        // Stay above the lava layer, however high it reaches.
        var bottom = context.Height - Math.Max(BottomMargin, context.Options.LavaLayerHeight + 5);
        var availableDepth = bottom - top;
        var minCount = Math.Max(0, context.Options.BigCavernMinCount);
        var maxCount = Math.Max(minCount, context.Options.BigCavernMaxCount);
        if (availableDepth < 20 || maxCount == 0)
        {
            return;
        }

        // Own random source, so adding caverns does not change what the later steps make for a seed.
        var rnd = new Random(unchecked(context.Seed * 31 + 0x4B1C));
        var count = rnd.Next(minCount, maxCount + 1);
        var themes = Shuffle(rnd, Themes);
        var placed = new List<Rectangle>();

        for (int i = 0; i < count; i++)
        {
            if (TryPickArea(context, rnd, top, bottom, placed, out var area))
            {
                // Only more caverns than themes repeat a theme; those caverns then share its zone.
                var theme = themes[placed.Count % themes.Length];
                var zone = GetThemeZone(context, rnd, theme);
                placed.Add(area);
                Carve(context, rnd, area, zone, theme);
            }
        }
    }

    /// <summary>
    /// The zone of the theme's caverns, set up the first time the theme is used.
    /// </summary>
    private static WorldZone GetThemeZone(WorldContext context, Random rnd, Theme theme)
    {
        var name = ZoneName(theme.Name);
        var isNew = !context.Data.Zones.ContainsKey(name);
        var zone = context.GetZone(name, (int)theme.Tint.GetHue());
        if (isNew)
        {
            ConfigureZone(rnd, theme, zone.Settings);
        }

        return zone;
    }

    private static T[] Shuffle<T>(Random rnd, T[] items)
    {
        var result = (T[])items.Clone();
        for (int i = result.Length - 1; i > 0; i--)
        {
            var j = rnd.Next(i + 1);
            (result[i], result[j]) = (result[j], result[i]);
        }

        return result;
    }

    /// <summary>
    /// Picks a box for a cavern that does not overlap the ones placed already.
    /// </summary>
    private static bool TryPickArea(WorldContext context, Random rnd, int top, int bottom, List<Rectangle> placed, out Rectangle area)
    {
        var sizeModifier = context.Options.BigCavernSizeModifier;
        var availableDepth = bottom - top;

        for (int attempt = 0; attempt < 20; attempt++)
        {
            var width = (int)(context.Width * (0.22 + rnd.NextDouble() * 0.12) * sizeModifier);
            width = Math.Clamp(width, 30, context.Width - 10);

            var height = (int)(width * (0.45 + rnd.NextDouble() * 0.2));
            height = Math.Clamp(height, 15, availableDepth);

            var x = rnd.Next(5, Math.Max(6, context.Width - width - 5));
            var y = rnd.Next(top, Math.Max(top + 1, bottom - height));

            var candidate = new Rectangle(x, y, width, height);
            var spaced = Rectangle.Inflate(candidate, 10, 10);
            if (placed.Any(p => p.IntersectsWith(spaced)))
            {
                continue;
            }

            area = candidate;
            return true;
        }

        area = Rectangle.Empty;
        return false;
    }

    private static void Carve(WorldContext context, Random rnd, Rectangle area, WorldZone zone, Theme theme)
    {
        var open = Seed(rnd, area.Width, area.Height);

        for (int i = 0; i < SmoothIterations; i++)
        {
            open = Smooth(open, i < PillarIterations);
        }

        open = KeepLargestRegion(open);

        var underGround = context.GetZone(GenerateBaseStep.UnderGroundZoneName);
        var empty = new FlexBlock(PixelBlock.Empty);

        for (int lx = 0; lx < area.Width; lx++)
        {
            for (int ly = 0; ly < area.Height; ly++)
            {
                if (!open[lx, ly]) continue;

                var x = area.X + lx;
                var y = area.Y + ly;
                context.PlaceBlock(WorldLayer.Foreground, x, y, empty);
                context.PlaceBlock(WorldLayer.Overlay, x, y, empty);

                for (int dx = -ZonePadding; dx <= ZonePadding; dx++)
                {
                    for (int dy = -ZonePadding; dy <= ZonePadding; dy++)
                    {
                        // Keep cells in only one zone, so the cavern settings are not mixed with the underground ones.
                        zone.Add(x + dx, y + dy);
                        underGround.Remove(x + dx, y + dy);
                    }
                }
            }
        }

        PlaceMinerals(context, rnd, area, open, theme);
        PlaceMineralVeins(context, rnd, area, open, zone, theme);
        PlaceTorches(context, rnd, area, open, theme);
    }

    /// <summary>
    /// Grows blobs of the theme's minerals in the cavern walls, with crystals on the floor next to them.
    /// </summary>
    private static void PlaceMinerals(WorldContext context, Random rnd, Rectangle area, bool[,] open, Theme theme)
    {
        var walls = new List<(int x, int y)>();
        var floors = new List<(int x, int y)>();

        for (int lx = 0; lx < area.Width; lx++)
        {
            for (int ly = 0; ly < area.Height; ly++)
            {
                var x = area.X + lx;
                var y = area.Y + ly;

                if (open[lx, ly])
                {
                    if (context.IsSolidBlock(x, y + 1)) floors.Add((x, y));
                }
                else if (TouchesOpen(open, lx, ly))
                {
                    walls.Add((x, y));
                }
            }
        }

        if (walls.Count == 0) return;

        var clusters = Math.Max(2, CountOpen(open) / CellsPerMineralCluster);
        var minerals = new HashSet<(int x, int y)>();

        for (int i = 0; i < clusters; i++)
        {
            var (cx, cy) = walls[rnd.Next(walls.Count)];
            var block = new FlexBlock(theme.Minerals[rnd.Next(theme.Minerals.Length)]);
            var radius = 1.5 + rnd.NextDouble() * 2;
            var reach = (int)Math.Ceiling(radius);

            for (int dx = -reach; dx <= reach; dx++)
            {
                for (int dy = -reach; dy <= reach; dy++)
                {
                    // A little jitter on the radius keeps the blobs from looking like circles.
                    if (dx * dx + dy * dy > radius * radius + rnd.NextDouble() * 2) continue;

                    var x = cx + dx;
                    var y = cy + dy;
                    if (!context.IsSolidBlock(x, y) || IsOpenAt(area, open, x, y)) continue;
                    if (x < 0 || x >= context.Width || y < 0 || y >= context.Height) continue;

                    context.PlaceBlock(WorldLayer.Foreground, x, y, block);
                    minerals.Add((x, y));
                }
            }
        }

        var crystal = new FlexBlock(theme.Crystal);
        foreach (var (x, y) in floors)
        {
            var nearMinerals = minerals.Contains((x, y + 1)) || minerals.Contains((x - 1, y)) || minerals.Contains((x + 1, y));
            if (nearMinerals && rnd.NextDouble() < CrystalChance)
            {
                context.PlaceBlock(WorldLayer.Foreground, x, y, crystal);
            }
        }
    }

    /// <summary>
    /// Runs short, wandering veins of the theme's minerals through the solid rock of the cavern zone,
    /// replacing the cave blocks there.
    /// </summary>
    private static void PlaceMineralVeins(WorldContext context, Random rnd, Rectangle area, bool[,] open, WorldZone zone, Theme theme)
    {
        var rock = new List<(int x, int y)>();
        var bounds = Rectangle.Inflate(area, ZonePadding, ZonePadding);

        for (int x = bounds.Left; x < bounds.Right; x++)
        {
            for (int y = bounds.Top; y < bounds.Bottom; y++)
            {
                if (IsCaveRock(context, area, open, zone, x, y)) rock.Add((x, y));
            }
        }

        if (rock.Count == 0) return;

        var veins = Math.Max(3, CountOpen(open) / CellsPerMineralVein);
        for (int i = 0; i < veins; i++)
        {
            var (x, y) = rock[rnd.Next(rock.Count)];
            var block = new FlexBlock(theme.Minerals[rnd.Next(theme.Minerals.Length)]);
            var length = rnd.Next(4, 10);

            for (int step = 0; step < length; step++)
            {
                if (IsCaveRock(context, area, open, zone, x, y))
                {
                    context.PlaceBlock(WorldLayer.Foreground, x, y, block);
                }

                // Mostly sideways, so veins look like layers in the rock.
                if (rnd.NextDouble() < 0.7) x += rnd.Next(2) == 0 ? -1 : 1;
                else y += rnd.Next(2) == 0 ? -1 : 1;
            }
        }
    }

    /// <summary>
    /// Solid, non-mineral rock inside the cavern zone.
    /// </summary>
    private static bool IsCaveRock(WorldContext context, Rectangle area, bool[,] open, WorldZone zone, int x, int y)
    {
        if (x < 0 || x >= context.Width || y < 0 || y >= context.Height) return false;
        if (!zone.Contains(x, y) || IsOpenAt(area, open, x, y) || !context.IsSolidBlock(x, y)) return false;

        return !context.Data.Blocks[(int)WorldLayer.Foreground, x, y].Block.ToString().StartsWith("Minerals");
    }

    /// <summary>
    /// Stands the theme's torches on the cavern floor, spread out so the whole chamber gets some light.
    /// </summary>
    private static void PlaceTorches(WorldContext context, Random rnd, Rectangle area, bool[,] open, Theme theme)
    {
        var floors = new List<(int x, int y)>();
        for (int lx = 0; lx < area.Width; lx++)
        {
            for (int ly = 0; ly < area.Height; ly++)
            {
                var x = area.X + lx;
                var y = area.Y + ly;

                // Free cell (no crystal) on solid ground.
                if (open[lx, ly] && !context.IsSolidBlock(x, y) && IsEmpty(context, x, y) && context.IsSolidBlock(x, y + 1))
                {
                    floors.Add((x, y));
                }
            }
        }

        // Shuffle, then take spots that are far enough from the torches placed already.
        for (int i = floors.Count - 1; i > 0; i--)
        {
            var j = rnd.Next(i + 1);
            (floors[i], floors[j]) = (floors[j], floors[i]);
        }

        var target = Math.Max(3, CountOpen(open) / CellsPerTorch);
        var torches = new List<(int x, int y)>();
        var torch = new FlexBlock(theme.Torch);

        foreach (var spot in floors)
        {
            if (torches.Count >= target) break;
            if (torches.Any(t => Math.Abs(t.x - spot.x) < TorchSpacing && Math.Abs(t.y - spot.y) < TorchSpacing)) continue;

            context.PlaceBlock(WorldLayer.Foreground, spot.x, spot.y, torch);
            torches.Add(spot);
        }
    }

    private static bool IsEmpty(WorldContext context, int x, int y)
    {
        return context.Data.Blocks[(int)WorldLayer.Foreground, x, y].Block == PixelBlock.Empty;
    }

    private static bool IsOpenAt(Rectangle area, bool[,] open, int x, int y)
    {
        var lx = x - area.X;
        var ly = y - area.Y;
        return lx >= 0 && lx < area.Width && ly >= 0 && ly < area.Height && open[lx, ly];
    }

    private static bool TouchesOpen(bool[,] open, int x, int y)
    {
        var width = open.GetLength(0);
        var height = open.GetLength(1);
        return (x > 0 && open[x - 1, y]) || (x < width - 1 && open[x + 1, y])
            || (y > 0 && open[x, y - 1]) || (y < height - 1 && open[x, y + 1]);
    }

    private static int CountOpen(bool[,] open)
    {
        var count = 0;
        foreach (var cell in open)
        {
            if (cell) count++;
        }

        return count;
    }

    /// <summary>
    /// Random fill that is denser towards the edge of an ellipse, so the automaton grows one rounded chamber.
    /// </summary>
    private static bool[,] Seed(Random rnd, int width, int height)
    {
        var open = new bool[width, height];
        var cx = (width - 1) / 2.0;
        var cy = (height - 1) / 2.0;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                var dx = (x - cx) / cx;
                var dy = (y - cy) / cy;
                var d = dx * dx + dy * dy;
                if (d >= 1) continue;

                var wallChance = 0.38 + 0.55 * d * d;
                open[x, y] = rnd.NextDouble() >= wallChance;
            }
        }

        return open;
    }

    /// <summary>
    /// One automaton step: a cell becomes wall with 5 or more walls around it (itself included).
    /// With <paramref name="openPillars"/>, a cell with almost no walls within 2 cells becomes a wall too, so
    /// large open areas get pillars.
    /// </summary>
    private static bool[,] Smooth(bool[,] open, bool openPillars)
    {
        var width = open.GetLength(0);
        var height = open.GetLength(1);
        var next = new bool[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                var near = CountWalls(open, x, y, 1);
                var wall = near >= 5;

                if (openPillars && !wall)
                {
                    wall = CountWalls(open, x, y, 2) <= 2;
                }

                next[x, y] = !wall;
            }
        }

        return next;
    }

    /// <summary>
    /// Walls in the square of the given radius around a cell. Cells outside the grid count as wall.
    /// </summary>
    private static int CountWalls(bool[,] open, int x, int y, int radius)
    {
        var width = open.GetLength(0);
        var height = open.GetLength(1);
        var count = 0;

        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                var nx = x + dx;
                var ny = y + dy;
                if (nx < 0 || nx >= width || ny < 0 || ny >= height || !open[nx, ny])
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>
    /// Fills every open pocket except the largest, so a cavern is one connected chamber.
    /// </summary>
    private static bool[,] KeepLargestRegion(bool[,] open)
    {
        var width = open.GetLength(0);
        var height = open.GetLength(1);
        var region = new int[width, height];
        var bestRegion = 0;
        var bestSize = 0;
        var nextRegion = 1;
        var queue = new Queue<(int x, int y)>();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (!open[x, y] || region[x, y] != 0) continue;

                var id = nextRegion++;
                var size = 0;
                region[x, y] = id;
                queue.Enqueue((x, y));

                while (queue.Count > 0)
                {
                    var (cx, cy) = queue.Dequeue();
                    size++;

                    foreach (var (nx, ny) in new[] { (cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1) })
                    {
                        if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                        if (!open[nx, ny] || region[nx, ny] != 0) continue;

                        region[nx, ny] = id;
                        queue.Enqueue((nx, ny));
                    }
                }

                if (size > bestSize)
                {
                    bestSize = size;
                    bestRegion = id;
                }
            }
        }

        var result = new bool[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                result[x, y] = bestRegion != 0 && region[x, y] == bestRegion;
            }
        }

        return result;
    }

    private static void ConfigureZone(Random rnd, Theme theme, Zone settings)
    {
        var tint = theme.Tint;

        settings.Lighting = ZoneLightingState.On;
        settings.LightColor = Darken(tint, 0.55);
        settings.LightFeatherTop = 150;
        settings.LightFeatherRight = 150;
        settings.LightFeatherBottom = 150;
        settings.LightFeatherLeft = 150;
        settings.LightSmoothing = 125;
        settings.LightMarginBottom = 150;
        settings.LightMarginTop = 150;
        settings.LightMarginRight = 150;
        settings.LightMarginLeft = 150;

        settings.PlayerLight = ZonePlayerLightState.On;
        settings.PlayerLightRadius = 384;
        settings.PlayerLightStrength = 100;
        settings.PlayerLightColor = Color.FromArgb(0xFF, 0xFA, 0xCF);

        settings.Fog = ZoneFogState.On;
        settings.FogColor = tint;
        settings.FogOpacity = 80;
        settings.FogDensity = 40;
        settings.FogSpeed = 25;
        settings.FogDirection = rnd.Next(2) == 0 ? 90 : 270;
        settings.FogFeatherTop = 128;
        settings.FogFeatherRight = 128;
        settings.FogFeatherBottom = 128;
        settings.FogFeatherLeft = 128;
        settings.FogSmoothing = 125;
    }

    private static Color Darken(Color color, double factor)
    {
        return Color.FromArgb(
            (int)(color.R * factor),
            (int)(color.G * factor),
            (int)(color.B * factor));
    }
}
