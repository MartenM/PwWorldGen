using Microsoft.Extensions.Logging;
using PwWorldGen.App.Services.Generator.Dungeon.Implementations;
using PwWorldGen.App.Services.Generator.Step;
using PwWorldGen.App.Services.Generator.Step.Structures;

namespace PwWorldGen.App.Services.Generator;

/// <summary>
/// The world generator service.
/// </summary>
public class WorldGeneratorService
{
    private ILogger<WorldGeneratorService> _logger;
    private List<IWorldGeneratorStep> _steps;

    public WorldGeneratorService(ILogger<WorldGeneratorService> logger)
    {
        _logger = logger;

        _steps = new List<IWorldGeneratorStep>();
        
        _steps.Add(new GenerateBaseStep());
        _steps.Add(new GenerateStonePatchesStep());
        _steps.Add(new OreVeinsStep());
        
        _steps.Add(new CaveGeneratorStep());
        _steps.Add(new BigCavernStep());
        _steps.Add(new WaterBodiesStep());
        _steps.Add(new LiquidPoolStep());
        _steps.Add(new IceCaveStep());

        
        _steps.Add(new GenerateSimpleFoliage());
        _steps.Add(new HugeTreeStep());
        _steps.Add(new CloudGeneratorStep());
        
        _steps.Add(new JungleTempleGenerator());
        _steps.Add(new VinesDungeon());
        
        _steps.Add(new WorldSpawn());
        _steps.Add(new TreasureStep());
    }

    /// <summary>
    /// Generate a new world. Returns <see cref="WorldData"/> that can be placed in the world.
    /// </summary>
    /// <param name="seed"></param>
    /// <param name="width"></param>
    /// <param name="height"></param>
    /// <param name="options"></param>
    /// <returns></returns>
    public WorldData Generate(int seed, int width, int height, WorldGeneratorOptions options)
    {
        var context = new WorldContext(width, height, seed, options);

        for (int i = 0; i < _steps.Count; i++)
        {
            var step = _steps[i];
            
            _logger.LogInformation("Applying step: {StepName}", step.GetType().Name);
            step.Apply(context);
        }
        
        return context.Data;
    }
}