using System.Drawing;
using Microsoft.Extensions.Logging;
using PixelPilot.Client;
using PixelPilot.Client.World;
using PwWorldGen.App.Services;
using PwWorldGen.App.Services.Generator;

namespace PwWorldGen.App.CaveGame;

/// <summary>
/// Everything needed to generate one cave game world. Generating the same plan twice gives the same world.
/// </summary>
public record CaveWorldPlan(int Seed, WorldPreset Preset, WorldGeneratorOptions Options);

/// <summary>
/// Plans, generates and places cave game worlds. Used by the game loop for every round,
/// and by the generate command to view worlds without playing a round.
/// </summary>
public class CaveWorldBuilder
{
    private readonly ILogger<CaveWorldBuilder> _logger;
    private readonly PixelPilotClient _client;
    private readonly PixelWorld _realWorld;
    private readonly WorldGeneratorService _worldGenerator;
    private readonly CaveGameWorld _caveGameWorld;

    public CaveWorldBuilder(ILogger<CaveWorldBuilder> logger, PixelPilotClient client, PixelWorld realWorld, WorldGeneratorService worldGenerator, CaveGameWorld caveGameWorld)
    {
        _logger = logger;
        _client = client;
        _realWorld = realWorld;
        _worldGenerator = worldGenerator;
        _caveGameWorld = caveGameWorld;
    }

    /// <summary>
    /// The number of treasures hidden for a round with this many players: fewer treasures with more players.
    /// </summary>
    public static int TreasureCountFor(int playerCount) => Math.Max(1, 6 - playerCount / 2);

    /// <summary>
    /// Creates the plan for a world: the base options of a round, with the preset applied on top.
    /// </summary>
    /// <param name="treasureCount">The number of treasures to hide, see <see cref="TreasureCountFor"/>.</param>
    /// <param name="seed">The seed, or null for a random one.</param>
    /// <param name="preset">The preset, or null to pick one like a normal round does (<see cref="WorldPresets.Pick"/>).</param>
    public CaveWorldPlan CreatePlan(int treasureCount, int? seed = null, WorldPreset? preset = null)
    {
        var options = new WorldGeneratorOptions
        {
            GroundBaseY = 60,
            TreasureAmount = treasureCount,
            LightMinBrightness = 0,
            LightMaxBrightness = 50,
        };

        preset ??= WorldPresets.Pick(Random.Shared);
        preset.Apply(options, new Size(_realWorld.Width, _realWorld.Height));

        return new CaveWorldPlan(seed ?? Random.Shared.Next(10000), preset, options);
    }

    /// <summary>
    /// Generates the plan's world and places it in the real world, zones included, then waits until everything is sent.
    /// </summary>
    /// <param name="plan">The world to build.</param>
    /// <param name="revealAll">
    /// False hides everything players cannot reach from spawn, like in a round.
    /// True shows the whole world, to look at what was generated.
    /// </param>
    public async Task Build(CaveWorldPlan plan, bool revealAll, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Generating world with seed {Seed} and preset {Preset}", plan.Seed, plan.Preset.Name);

        var world = _worldGenerator.Generate(plan.Seed, _realWorld.Width, _realWorld.Height, plan.Options);
        cancellationToken.ThrowIfCancellationRequested();

        _caveGameWorld.SetWorldData(world);

        if (revealAll)
        {
            _caveGameWorld.RevealAll();
        }
        else
        {
            _caveGameWorld.FloodFromSpawn();
        }

        _caveGameWorld.Reconstruct();
        await _caveGameWorld.SyncZones();

        await _client.WaitForEmptyQueue();
    }
}
