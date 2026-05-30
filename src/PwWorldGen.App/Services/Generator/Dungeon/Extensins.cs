namespace PwWorldGen.App.Services.Generator.Dungeon;

public static  class Extensions
{
    public static DungeonPart.ExtensionDirection Revert(this DungeonPart.ExtensionDirection direction)
    {
        switch (direction)
        {
            case DungeonPart.ExtensionDirection.Down:
                return DungeonPart.ExtensionDirection.Up;
            case DungeonPart.ExtensionDirection.Up:
                return DungeonPart.ExtensionDirection.Down;
            case DungeonPart.ExtensionDirection.Left:
                return DungeonPart.ExtensionDirection.Right;
            case DungeonPart.ExtensionDirection.Right:
                return DungeonPart.ExtensionDirection.Left;
            default:
                throw new ArgumentOutOfRangeException(nameof(direction), direction, null);
        }
    }
}