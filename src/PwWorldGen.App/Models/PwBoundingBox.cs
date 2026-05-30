using System.Drawing;

namespace PwWorldGen.App.Services;

public class PwBoundingBox
{
    public required Point Point { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }

    public bool IsInBox(int x, int y)
    {
        if (x < Point.X || x >= Point.X + Width) return false;
        if (y < Point.Y || y >= Point.Y + Height) return false;
        return true;
    }
    
    public bool IsInBox(Point test)
    {
        return IsInBox(test.X, test.Y);
    }
    
    public int TopLeftX => Point.X;
    public int TopLeftY => Point.Y;
}