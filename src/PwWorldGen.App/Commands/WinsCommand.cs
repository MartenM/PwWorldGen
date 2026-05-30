using Microsoft.EntityFrameworkCore;
using PixelPilot.ChatCommands;
using PixelPilot.ChatCommands.Commands;
using PwWorldGen.App.Domain;
using PwWorldGen.App.Services;

namespace PwWorldGen.App.Commands;

public class WinsCommand : ChatCommand
{
    private IDbContextFactory<CaveGameContext> _contextFactory;
    
    public WinsCommand(IDbContextFactory<CaveGameContext> contextFactory) : base("wins", "Show your wins", null)
    {
        _contextFactory = contextFactory;
        IsAsync = true;
    }

    public override async Task ExecuteCommand(ICommandSender sender, string fullCommand, string[] args)
    {
        var profile = (sender.Player as CavePlayer)?.Profile;
        if (profile == null)
        {
            return;
        }

        if (args.Length == 1)
        {
            var otherPlayerName = args[0];
            
            await using var context = await _contextFactory.CreateDbContextAsync();
            var otherProfile = context.Profiles.FirstOrDefault(p => p.Username ==  otherPlayerName);
            if (otherProfile == null)
            {
                sender.SendMessage("That player has never played!");
                return;
            }
            
            sender.SendMessage($"{otherProfile.Username} has {otherProfile.Wins} normal wins and {otherProfile.PracticeWins} practice wins.");
            return;
        }
        
        sender.SendMessage($"You have {profile.Wins} normal wins and {profile.PracticeWins} practice wins.");
    }
}