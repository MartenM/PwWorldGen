using PixelPilot.Client.World.Zones;

namespace PwWorldGen.App.Services;

/// <summary>
/// A zone produced during generation. Buffered in <see cref="WorldData"/> and applied to the real world afterwards.
/// </summary>
public class WorldZone
{
    public WorldZone(string name, int width, int height, int hue = 0)
    {
        Name = name;
        Membership = new bool[width, height];
        Settings = new Zone { Name = name, Hue = hue };
    }

    public string Name { get; }

    /// <summary>
    /// Settings (lighting, fog, camera, ...) of the zone. Applied to the real world zone on every sync.
    /// Name, size and membership are managed by <see cref="WorldZone"/> itself.
    /// </summary>
    public Zone Settings { get; }

    /// <summary>
    /// Editor color of the zone. Only used when the zone does not exist yet in the real world.
    /// </summary>
    public int Hue
    {
        get => Settings.Hue;
        set => Settings.Hue = value;
    }

    /// <summary>
    /// Membership mask, indexed as [x, y].
    /// </summary>
    public bool[,] Membership { get; }

    public int Width => Membership.GetLength(0);
    public int Height => Membership.GetLength(1);

    public void Add(int x, int y) => Set(x, y, true);

    public void Remove(int x, int y) => Set(x, y, false);

    public bool Contains(int x, int y)
    {
        return x >= 0 && x < Width && y >= 0 && y < Height && Membership[x, y];
    }

    private void Set(int x, int y, bool value)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
        {
            return;
        }

        Membership[x, y] = value;
    }
}
