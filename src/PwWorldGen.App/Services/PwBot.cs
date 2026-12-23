using Google.Protobuf;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PixelPilot.Client;
using PixelPilot.Client.Extensions;
using PixelPilot.Client.Players.Basic;
using PixelPilot.Client.World;
using PixelPilot.Client.World.Blocks.Placed;
using PixelPilot.Structures.Converters.Migrations.Migrations;
using PwWorldGen.App.CaveGame;
using PwWorldGen.App.Commands;
using PwWorldGen.App.Domain;
using PwWorldGen.App.Options;
using PwWorldGen.App.Services.Generator;

namespace PwWorldGen.App.Services;

/// <summary>
/// Main bot setup and wiring.
/// </summary>
public class PwBot
{
    private ILogger<PwBot> _logger;
    private PixelPilotClient _client;
    private BotOptions _botOptions;
    private PixelWorld _world;
    private CaveGamePlayerManager _playerManager;
    private CaveGameInstance _caveGameInstance;
    private IDbContextFactory<CaveGameContext>  _dbContextFactory;

    public PwBot(PixelPilotClient client, IOptions<BotOptions> botOptions, ILogger<PwBot> logger, CaveGamePlayerManager playerManager, PixelWorld world, CaveGameInstance caveGameInstance, IDbContextFactory<CaveGameContext> dbContextFactory)
    {
        _client = client;
        _logger = logger;
        _playerManager = playerManager;
        _world = world;
        _caveGameInstance = caveGameInstance;
        _dbContextFactory = dbContextFactory;
        _botOptions = botOptions.Value;
        
        _client.OnPacketReceived += _world.HandlePacket;

        _client.OnPacketReceived += OnPacketReceived;

        _client.OnPacketReceived += _playerManager.HandlePacket;
    }

    private void OnPacketReceived(object sender, IMessage packet)
    {
        
    }

    public async Task Start()
    {
        // Execute migrations
        await using var context = await _dbContextFactory.CreateDbContextAsync();
        if ((await context.Database.GetPendingMigrationsAsync()).Any())
        {
            _logger.LogInformation("Executing migrations...");
            await context.Database.MigrateAsync();
        }
        
        await _client.Connect(_botOptions.WorldId);
        _client.SendChat("Connected!");
    }

    public async Task Stop()
    {
        await _client.Disconnect();
    }
}