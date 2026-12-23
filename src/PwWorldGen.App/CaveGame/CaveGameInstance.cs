using System.Drawing;
using Google.Protobuf;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PixelPilot.Client;
using PixelPilot.Client.Events;
using PixelPilot.Client.Extensions;
using PixelPilot.Client.Players;
using PixelPilot.Client.Players.Basic;
using PixelPilot.Client.World;
using PixelPilot.Client.World.Blocks;
using PixelPilot.Client.World.Blocks.Placed;
using PixelPilot.Client.World.Blocks.V2;
using PixelPilot.Client.World.Constants;
using PixelWalker.Networking.Protobuf.WorldPackets;
using PwWorldGen.App.Domain;
using PwWorldGen.App.Services;
using PwWorldGen.App.Services.Generator;

namespace PwWorldGen.App.CaveGame;

/// <summary>
/// Instance of CaveGame. Runs all management functionality for the game.
/// </summary>
public class CaveGameInstance
{
    private ILogger<CaveGameInstance> _logger { get; }
    private PixelPilotClient _client;
    private WorldGeneratorService _worldGenerator;
    private CaveGameWorld _caveGameWorld;
    private PixelWorld _realWorld;
    private IDbContextFactory<CaveGameContext> _contextFactory;
    private CaveGamePlayerManager _playerManager;
    public bool Enabled { get; private set; } = false;
    public GameState State { get; private set; } = GameState.None;

    public bool IsPracticeRound { get; private set; } = false;
    public CavePlayer? Winner { get; private set; } = null;

    private int _totalTicks = 0;
    private Timer WorldTicktimer;
    
    private Task? _gameLoopTask;
    private CancellationTokenSource _gameLoopCancellationTokenSource = new CancellationTokenSource();

    public CaveGameInstance(PixelPilotClient client, ILogger<CaveGameInstance> logger, WorldGeneratorService worldGenerator, CaveGameWorld caveGameWorld, PixelWorld realWorld, CaveGamePlayerManager playerManager, IDbContextFactory<CaveGameContext> contextFactory)
    {
        _client = client;
        _logger = logger;
        _worldGenerator = worldGenerator;
        _caveGameWorld = caveGameWorld;
        _realWorld = realWorld;
        _playerManager = playerManager;
        _contextFactory = contextFactory;

        _realWorld.OnBlocksPlaced += HandleBlockPlaced;

        _client.OnPacketReceived += HandlePacketReceived;

        WorldTicktimer = new Timer(state =>
        {
            if (Enabled)
            {
                DoWorldTick();
            }
        },  null, 25, 25);

        _playerManager.OnPlayerJoined += (sender, player) =>
        {
            _client.SendPm(player, "Welcome to Cave Game! Find the hidden treasure to win! 💎");
        };
    }

    private void DoWorldTick()
    {
        _totalTicks++;

        if (_totalTicks % 4 == 0)
        {
            _caveGameWorld.Simulate();
        }
        
        _caveGameWorld.SendVisibilityBlockUpdate();
        _caveGameWorld.SendQueuedBlockUpdates();
    }
    
    private void HandleBlockPlaced(object sender, BlocksPlacedEvent blocksEvent)
    {
        if (blocksEvent.UserId == _client.BotId)
        {
            return;
        }

        if (Enabled)
        {
            _caveGameWorld.HandleBlockPlaced(blocksEvent);
        }
    }

    private void HandlePacketReceived(object sender, IMessage packet)
    {
        if (packet is PlayerMovedPacket movedPacket)
        {
            HandleMovePacket(movedPacket);
        }
    }

    private void HandleMovePacket(PlayerMovedPacket movedPacket)
    {
        var player = _playerManager.GetPlayer(movedPacket.PlayerId);
        if (player == null) return;
        if (player.Godmode) return;

        if (!Enabled)
        {
            return;
        }

        if (HandleLaddering(movedPacket)) return;

        HandleDig(movedPacket, player);
    }

    private bool HandleLaddering(PlayerMovedPacket movedPacket)
    {
        if (movedPacket.Horizontal == 0 && movedPacket.Vertical == -1 && Math.Abs(movedPacket.ModifierX) < 0.1)
        {
            int x = (int) Math.Round(movedPacket.Position.X / 16.0) + movedPacket.Horizontal;
            int y = (int) Math.Round(movedPacket.Position.Y / 16.0) + movedPacket.Vertical;
            
            if (x < 0 || x >= _realWorld.Width || y < 0 || y >= _realWorld.Height) return true;

            var block = _caveGameWorld.VirtualWorldData.Blocks[(int) WorldLayer.Foreground, x, y];
            if (!_caveGameWorld.CanDigBlock(block) || _caveGameWorld.VirtualWorldData.IsInvisibleBlock(x, y) || _caveGameWorld.VirtualWorldData.IsSolidBlock(x, y))
            {
                return false;
            }
            
            _caveGameWorld.QueueBlockUpdate(WorldLayer.Foreground, x, y, new FlexBlock(PixelBlock.GravityDot));
            _caveGameWorld.QueueBlockUpdate(WorldLayer.Background, x, y, new FlexBlock(PixelBlock.MedievalWoodBg));
            return true;
        }

        return false;
    }

    private void HandleDig(PlayerMovedPacket movedPacket, Player player)
    {
        if (movedPacket.Horizontal == 0 && movedPacket.Vertical == 0)
        {
            return;
        }
        
        // Diggy dig.
        int x = (int)movedPacket.Position.X / 16 + movedPacket.Horizontal;
        int y = (int)movedPacket.Position.Y / 16 + movedPacket.Vertical;

        if (x < 0 || x >= _realWorld.Width || y < 0 || y >= _realWorld.Height) return;

        var block = _caveGameWorld.VirtualWorldData.Blocks[(int) WorldLayer.Foreground, x, y];
        if (!_caveGameWorld.CanDigBlock(block) || _caveGameWorld.VirtualWorldData.IsInvisibleBlock(x, y))
        {
            return;
        }
            
        _caveGameWorld.QueueBlockUpdate(WorldLayer.Foreground, x, y, new FlexBlock(PixelBlock.Empty));

        var worldX = x;
        var worldY = y;

        // Now fill in a 3x3 area for the floodfill of this block.
        for (int dx = -2; dx <= 2; dx++)
        {
            for (int dy = -2; dy <= 2; dy++)
            {
                _caveGameWorld.DiscoverTile(worldX + dx, worldY + dy);
                if (worldX + dx < 0 || worldX + dx >= _realWorld.Width || worldY + dy < 0 ||
                    worldY + dy >= _realWorld.Height) continue;
                
                if (!_caveGameWorld.VirtualWorldData.IsSolidBlock(worldX + dx, worldY + dy))
                {
                    _caveGameWorld.FloodDiscovery(worldX + dx, worldY + dy);
                }
            }
        }
        
        // Check if this was the winning block
        if (block.Block == PixelBlock.PirateChestBrown)
        {
            HandlePlayerMinesWin(x, y, player);
        }
    }

    public void HandlePlayerMinesWin(int x, int y, IPixelPlayer player)
    {
        if (Winner != null)
        {
            return;
        }
        
        var fireworkArgs = new Dictionary<string, object>();
        fireworkArgs.Add("start_color", Color.Gold.ToUint());
        fireworkArgs.Add("fade_to_color", Color.White.ToUint());
        ScatterBlocks(WorldLayer.Foreground, x, y, 10, 10, new FlexBlock(PixelBlock.Fireworks, fireworkArgs));
        
        _client.SendChat($"/tp @a {x} {y}", prefix: false);
        _client.SendChat($"/givecrown #{player.Id} {x} {y}", prefix: false);
        _client.SendChat($"🏆 {player.Username} has found the treasure!");
        
        Winner = player as CavePlayer;
    }

    public void ScatterBlocks(WorldLayer layer, int x, int y, int radius, int amount, IPixelBlock block, bool replace = false)
    {
        var retries = 0;
        
        for (int i = 0; i < amount + retries; i++)
        {
            var dx = Random.Shared.Next(radius) - radius / 2;
            var dy = Random.Shared.Next(radius) - radius / 2;

            if (_caveGameWorld.VirtualWorldData.IsSolidBlock(x + dx, y + dy))
            {
                retries = Math.Min(retries + 1, 5);
                continue;
            }
            
            _caveGameWorld.QueueBlockUpdate(layer, x + dx, y + dy, block);
        }
    }

    public async Task StartRound()
    {
        await StopAndCleanup();

        State = GameState.Setup;
        _gameLoopTask = Task.Run(async () =>
        {
            try
            {
                await GameLoop(_gameLoopCancellationTokenSource.Token);
            }
            catch (TaskCanceledException ex)
            {
                // NOP
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception during game.");
            }
        });
    }

    public async Task StopAndCleanup()
    {
        Enabled = false;
        Winner = null;
        State = GameState.CleanUp;
        
        await _client.WaitForEmptyQueue();
        await Task.Delay(100);
        
        if (_gameLoopTask == null)
        {
            return;
        }
        
        await _gameLoopCancellationTokenSource.CancelAsync();
        await _gameLoopTask;

        _gameLoopTask = null;
        _gameLoopCancellationTokenSource.Dispose();
        _gameLoopCancellationTokenSource = new CancellationTokenSource();
    }

    public async Task GameLoop(CancellationToken cancellationToken)
    {
        Enabled = false;
        State = GameState.Setup;
        
        _client.SendChat("/toast @a ⚙️ Preparing new world... ⚙️ 4000 none", prefix: false);
        
        // _client.SendChat("/clearworld", prefix: false);
        await BoxPlayers(_playerManager.Players);

        await Task.Delay(500, cancellationToken);
        
        var seed = Random.Shared.Next(10000);

        IsPracticeRound = _playerManager.Players.Count() < 4;

        var treasureCount = Math.Max(1, 6 - _playerManager.Players.Count(p => !p.Godmode) / 2);
        var generatorOptions = new WorldGeneratorOptions
        {
            GroundBaseY = 60,
            TreasureAmount = treasureCount,
            GroundFreqModifier = 1.0,
            GroundMaxVariationModifier = 1.0,
            DungeonRoomsCountModifiers = 1,
            HugeTreeSpawnModifier = 1,
            LiquidPoolCountModifier = 1,
            LightMinBrightness = 0,
            LightMaxBrightness = 50,
        };

        var preset = WorldPresets.Pick(Random.Shared);
        preset.Apply(generatorOptions);
        _logger.LogInformation("Generating world with seed {Seed} and preset {Preset}", seed, preset.Name);

        var mirror = _worldGenerator.Generate(seed, _realWorld.Width, _realWorld.Height, generatorOptions);
        
        _caveGameWorld.SetWorldData(mirror);
        
        _caveGameWorld.FloodFromSpawn();
        _caveGameWorld.Reconstruct();

        await _caveGameWorld.SyncZones();

        // Just to be safe.
        await _client.WaitForEmptyQueue();
        await Task.Delay(500, cancellationToken);
        
        Enabled = true;
        
        _client.SendChat("/giveeffect @a speed 0", prefix: false);
        _client.SendChat("/resetplayer @a", prefix: false);
        _client.SendChat($"Good luck! 💎 {treasureCount} treasure(s) have been hidden! {(IsPracticeRound ? "(Practice Round)" : "(Normal Round)")}");

        if (preset != WorldPresets.Default)
        {
            _client.SendChat($"This round: {preset.Name}! {preset.Description}");
        }

        
        await Task.Delay(500, cancellationToken);
        
        await Task.Delay(1000, cancellationToken);
        
        State = GameState.Running;

        while (Winner == null && cancellationToken.IsCancellationRequested == false)
        {
            await Task.Delay(1000, cancellationToken);
        }

        if (Winner != null)
        {
            _client.SendChat($"/toast @a 🏆 {Winner.Username} has found the treasure! 🏆 10000 none", prefix: false);
            
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            context.Attach(Winner.Profile);

            if (IsPracticeRound)
            {
                Winner.Profile.PracticeWins++;
            }
            else
            {
                Winner.Profile.Wins++;
            }

            await context.SaveChangesAsync(cancellationToken);
        }
        
        await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
        State = GameState.Finished;
    }

    private async Task BoxPlayers(IEnumerable<IPixelPlayer> players)
    {
        int radius = 7;
        int x = 0;
        int y = _realWorld.Height - radius - 1;

        var blocks = new List<IPlacedBlock>();
        for (int dx = 0; dx < radius; dx++)
        {
            for (int dy = 0; dy < radius; dy++)
            {
                // Borders
                if (dx == 0 || dx == radius - 1 || dy == 0 || dy == radius - 1)
                {
                    blocks.Add(new PlacedBlock(x + dx, y + dy, WorldLayer.Foreground, new FlexBlock(PixelBlock.GenericStripedHazardBlack)));
                }
                else
                {
                    blocks.Add(new PlacedBlock(x + dx, y + dy, WorldLayer.Foreground, new FlexBlock(PixelBlock.GenericYellow)));
                    blocks.Add(new PlacedBlock(x + dx, y + dy, WorldLayer.Background, new FlexBlock(PixelBlock.BasicBlackBg)));
                    blocks.Add(new PlacedBlock(x + dx, y + dy, WorldLayer.Overlay, new FlexBlock(PixelBlock.Empty)));
                }
            }
        }

        _client.SendRange(blocks.ToChunkedPackets());
        await _client.WaitForEmptyQueue();
        await Task.Delay(100);

        // Teleport everyone into the center of the box
        int innerSize = radius - 2; // 5 for a 7x7 box
        int totalSpots = innerSize * innerSize;
        
        

        var tpPlayers = players.ToList();
        
        // Step size ensures maximal spacing when possible
        int step = Math.Max(1, totalSpots / Math.Max(tpPlayers.Count, 1));
        if (step >= 2)
        {
            step = 2;
        }
        
        for (int i = 0; i < tpPlayers.Count; i++)
        {
            var player = tpPlayers[i];

            int spot = (i * step) % totalSpots; // restart when full

            int localX = spot % innerSize;
            int localY = spot / innerSize;

            int tpX = x + 1 + localX; // +1 skips border
            int tpY = y + 1 + localY; // +1 skips border

            _client.SendChat($"/tp #{player.Id} {tpX} {tpY}", prefix: false);
        }
        
        await _client.WaitForEmptyQueue();
    }
}