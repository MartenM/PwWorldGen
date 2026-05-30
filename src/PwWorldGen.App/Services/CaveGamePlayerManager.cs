using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using Microsoft.Extensions.Logging;
using PixelPilot.Client.Players;
using PixelPilot.Client.Players.Basic;
using PixelWalker.Networking.Protobuf.WorldPackets;
using PwWorldGen.App.Domain;
using PwWorldGen.App.Domain.Models;

namespace PwWorldGen.App.Services;

public class CaveGamePlayerManager : PixelPlayerManager<CavePlayer>
{
    private IDbContextFactory<CaveGameContext> _contextFactory;
    private ILogger<CaveGamePlayerManager> _logger;

    public CaveGamePlayerManager(IDbContextFactory<CaveGameContext> contextFactory, ILogger<CaveGamePlayerManager> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    protected override CavePlayer CreatePlayer(PlayerJoinedPacket join)
    {
        var cavePlayer = new CavePlayer(join);
        
        _ = Task.Run(async () =>
        {
            try
            {
                using var context = await _contextFactory.CreateDbContextAsync();
                var profile = await context.Profiles.Where(p => p.Id == cavePlayer.AccountId).FirstOrDefaultAsync();

                if (profile == null)
                {
                    profile = new CaveGameProfile()
                    {
                        Id = cavePlayer.AccountId,
                        Username = cavePlayer.Username,
                    };
                    
                    await context.AddAsync(profile);
                    await context.SaveChangesAsync();
                }

                profile.Username = cavePlayer.Username;
                await context.SaveChangesAsync();
                
                cavePlayer.Profile = profile;
                
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Failed to load player profile and create player.");
            }
        });

        return cavePlayer;
    }
    
    
}