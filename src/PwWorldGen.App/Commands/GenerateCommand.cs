using PixelPilot.ChatCommands;
using PixelPilot.ChatCommands.Commands;
using PixelPilot.Client;
using PwWorldGen.App.CaveGame;
using PwWorldGen.App.Services;

namespace PwWorldGen.App.Commands;

/// <summary>
/// Generates and places a world the same way a round does, fully revealed, without starting a round.
/// Usage: generate [seed|random] [preset|random], or generate presets to list the presets.
/// </summary>
public class GenerateCommand : ChatCommand
{
    private readonly CaveWorldBuilder _worldBuilder;
    private readonly GameLoopWatcher _gameLoopWatcher;
    private readonly CaveGameInstance _caveGameInstance;
    private readonly CaveGamePlayerManager _playerManager;
    private readonly PixelPilotClient _client;

    public GenerateCommand(CaveWorldBuilder worldBuilder, GameLoopWatcher gameLoopWatcher, CaveGameInstance caveGameInstance, CaveGamePlayerManager playerManager, PixelPilotClient client)
        : base("generate", "Generate a world without playing. Args: [seed|random] [preset|random], or 'presets'.", "generate")
    {
        _worldBuilder = worldBuilder;
        _gameLoopWatcher = gameLoopWatcher;
        _caveGameInstance = caveGameInstance;
        _playerManager = playerManager;
        _client = client;
        IsAsync = true;
    }

    public override async Task ExecuteCommand(ICommandSender sender, string fullCommand, string[] args)
    {
        if (args.Length > 0 && args[0].Equals("presets", StringComparison.OrdinalIgnoreCase))
        {
            sender.SendMessage("Presets: " + string.Join(", ", WorldPresets.All.Select(p => p.Name)));
            return;
        }

        int? seed = null;
        if (args.Length > 0 && !args[0].Equals("random", StringComparison.OrdinalIgnoreCase))
        {
            if (!int.TryParse(args[0], out var parsedSeed))
            {
                sender.SendMessage($"'{args[0]}' is not a seed. Usage: generate [seed|random] [preset|random]");
                return;
            }

            seed = parsedSeed;
        }

        WorldPreset? preset = null;
        var presetName = string.Join(' ', args.Skip(1));
        if (presetName.Length > 0 && !presetName.Equals("random", StringComparison.OrdinalIgnoreCase))
        {
            preset = WorldPresets.Find(presetName);
            if (preset == null)
            {
                sender.SendMessage($"No preset matches '{presetName}'. Use 'generate presets' to list them.");
                return;
            }
        }

        // A round would fight over the world with us, so stop it first.
        await _gameLoopWatcher.Stop();
        await _caveGameInstance.StopAndCleanup();

        var treasureCount = CaveWorldBuilder.TreasureCountFor(_playerManager.Players.Count(p => !p.Godmode));
        var plan = _worldBuilder.CreatePlan(treasureCount, seed, preset);

        sender.SendMessage($"Generating seed {plan.Seed} with preset {plan.Preset.Name}...");
        await _worldBuilder.Build(plan, revealAll: true);

        _client.SendChat("/resetplayer @a", prefix: false);
        sender.SendMessage($"Done: seed {plan.Seed}, {plan.Preset.Name}, {treasureCount} treasure(s).");
    }
}
