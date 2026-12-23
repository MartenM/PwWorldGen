using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;
using PixelPilot.Structures;
using PixelPilot.Structures.Converters;

namespace PwWorldGen.App.Services.Generator.Step.Structures;

public class TreasureStep : IWorldGeneratorStep
{
    public string StepName => "Treasure";

    public void Apply(WorldContext context)
    {
        var baseStructurePath = Path.Combine(AppContext.BaseDirectory, "Data", "Structures", "treasure.json");
        var baseStructure = PilotSaveSerializer.Deserialize(File.ReadAllText(baseStructurePath));
        
        var airStructurePath = Path.Combine(AppContext.BaseDirectory, "Data", "Structures", "treasure-air.json");
        var airStructure = PilotSaveSerializer.Deserialize(File.ReadAllText(airStructurePath));
        
        for (int i = 0; i < context.Options.TreasureAmount; i++)
        {
            var padding = 25;

            var x = context.Rnd.Next(context.Width - 2 * padding) + padding;
            var minY = Math.Clamp(context.Options.TreasureMinY, padding, context.Height - padding - 1);
            var y = context.Rnd.Next(context.Height - padding - minY) + minY;

            Structure structure = null;
            if (y <= context.TerrainHeight[x] - 5)
            {
                structure = airStructure;
            }
            else
            {
                structure = baseStructure;
            }

            var invisibleBlocks = structure.Blocks.Select(b => b.Block.Block)
                .Distinct()
                .Where(b =>
                {
                    var name = b.ToString().ToLower();
                    return name.Contains("gold") || name.Contains("silver");
                }).ToList();
            
            // Place the structure
            context.PlaceStructure(structure, x, y, invisibleBlocks);
        }
    }
}