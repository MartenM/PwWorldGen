using System.Drawing;
using PixelPilot.Structures;

namespace PwWorldGen.App.Services.Generator.Dungeon;

public class DungeonPart
{
    public DungeonPart(string id, Structure subStructure, List<StructureExtensionPoint> extensions)
    {
        Id = id;
        SubStructure = subStructure;
        Extensions = extensions;
    }

    public string Id { get; private set; }
    public int Height => SubStructure.Height;
    public int Width => SubStructure.Width;
    
    public Structure SubStructure { get; private set; }
    public List<StructureExtensionPoint> Extensions { get; private set; }

    public class StructureExtensionPoint
    {
        /// <summary>
        /// Where in this part the connection point is.
        /// </summary>
        public Point Point { get; private set; }
        
        /// <summary>
        /// The references to the other parts that this connection may spawn.
        /// </summary>
        public List<StructureExtension> Extensions { get; private set; }
        
        /// <summary>
        /// The direction of this extension point.
        /// </summary>
        public ExtensionDirection Direction { get; private set; }
        
        public StructureExtensionPoint(Point point, List<StructureExtension> extensions, ExtensionDirection direction)
        {
            Point = point;
            Extensions = extensions;
            Direction = direction;
        }

        public StructureExtension GetRandomExtension(Random rnd)
        {
            var totalWeight = Extensions.Sum(e => e.Chance);
            if (totalWeight <= 0)
                throw new Exception("Total weight is equal to 0!");

            var roll = rnd.NextDouble() * totalWeight;

            double cumulative = 0;
            foreach (var e in Extensions)
            {
                cumulative += e.Chance;
                if (roll < cumulative)
                    return e;
            }

            // Fallback for floating-point edge cases
            return Extensions[^1];
        }
    }
    
    public class StructureExtension
    {
        public string Id { get; set; }
        public int Chance { get; set; }
        
        public StructureExtension(string id, int chance)
        {
            Id = id;
            Chance = chance;
        }
    }
    
    public enum ExtensionDirection
    {
        Up,
        Down,
        Left,
        Right,
    }
}