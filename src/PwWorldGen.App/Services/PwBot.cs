using Google.Protobuf;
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
using PwWorldGen.App.Options;
using PwWorldGen.App.Services.Generator;

namespace PwWorldGen.App.Services;

public class PwBot
{
    private ILogger<PwBot> _logger;
    private PixelPilotClient _client;
    private BotOptions _botOptions;
    private PixelWorld _world;
    private WorldGeneratorService _worldGenerator;
    private PlayerManager _playerManager;
    private CaveGameInstance _caveGameInstance;

    public PwBot(PixelPilotClient client, IOptions<BotOptions> botOptions, ILogger<PwBot> logger, WorldGeneratorService worldGenerator, PlayerManager playerManager, PixelWorld world, CaveGameInstance caveGameInstance)
    {
        _client = client;
        _logger = logger;
        _worldGenerator = worldGenerator;
        _playerManager = playerManager;
        _world = world;
        _caveGameInstance = caveGameInstance;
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
        await _client.Connect(_botOptions.WorldId);
        _client.SendChat("Connected!");
    }

    public async Task DoCaveGame()
    {
        await _caveGameInstance.StartRound();
    }

    public async Task Generate()
    {
        _client.SendChat("/clearworld", prefix: false);
        await Task.Delay(500);
        
        var seed = Random.Shared.Next(10000);

        var options = new WorldGeneratorOptions
        {
            GroundBaseY = 100,
            TreasureAmount = 10,
            DungeonRoomsCountModifiers = 1
        };
        
        var mirror = _worldGenerator.Generate(seed, _world.Width, _world.Height, options);

        var placedBlocks = new List<IPlacedBlock>();
        for (int i = 0; i < 3; i++)
        {
            for (int x = 0; x < _world.Width; x++)
            {
                for (int y = 0; y < _world.Height; y++)
                {
                    var block = mirror.Blocks[i, x, y];
                    if (block == null)
                    {
                        continue;
                    }
                    
                    placedBlocks.Add(new PlacedBlock(x, y, i, block));
                }
            }
        }

        var packets = placedBlocks.ToChunkedPackets();
        _client.SendRange(packets);

        await _client.WaitForEmptyQueue();
        _client.SendChat("/resetplayer @a", prefix: false);
    }

    public async Task Stop()
    {
        await _client.Disconnect();
    }
}