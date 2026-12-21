using PixelPilot.Client.World.Constants;

namespace PwWorldGen.App.Extensions;

public static class PixelBlockExtensions
{
    public static bool IsSolid(this PixelBlock? block)
    {
        if (block == null) return true;

        return block.IsSolid();
    }
    
    private static Dictionary<PixelBlock, bool> _isSolidCache = new Dictionary<PixelBlock, bool>();
    public static bool IsSolid(this PixelBlock block)
    {
        if (_isSolidCache.TryGetValue(block, out var result))
        {
            return result;
        }

        var newResult = DetermineSolidity(block);
        _isSolidCache[block] = newResult;
        
        return newResult;
    }

    private static bool DetermineSolidity(PixelBlock block)
    {
        switch (block)
        {
            case PixelBlock.Empty:
            case PixelBlock.GravityDot:
            case PixelBlock.ClimbableRopeVertical:
            case PixelBlock.CloudWhiteCenter:
            case PixelBlock.ToxicWasteBarrelOn:
            case PixelBlock.SwampSignToxic:
            case PixelBlock.MineStalactite:
            case PixelBlock.MineStalagmite:
            case PixelBlock.MineTorch:
            case PixelBlock.DungeonTorchYellow:
            case PixelBlock.DungeonTorchGreen:
            case PixelBlock.DungeonTorchBlue:
            case PixelBlock.DungeonTorchPurple:
            case PixelBlock.DungeonTorchRed:
            case PixelBlock.MineCrystalRed:
            case PixelBlock.MineCrystalYellow:
            case PixelBlock.MineCrystalGreen:
            case PixelBlock.MineCrystalCyan:
            case PixelBlock.MineCrystalBlue:
            case PixelBlock.MineCrystalPurple:
            case PixelBlock.MineCrystalWhite:
            case PixelBlock.MineCrystalBlack:
                return false;
        }

        var stringName = block.ToString().ToLower();

        var whiteListedWords = new List<string>()
        {
            "glow",
            "decoration",
            "climbable",
            "gravity",
            "flower",
            "bush"
        };

        foreach (var word in whiteListedWords)
        {
            if (stringName.Contains(word))
            {
                return false;
            }
        }

        return true;
    }
}