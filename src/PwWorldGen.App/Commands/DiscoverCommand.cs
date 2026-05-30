using PixelPilot.ChatCommands;
using PixelPilot.ChatCommands.Commands;
using PwWorldGen.App.CaveGame;

namespace PwWorldGen.App.Commands;

public class DiscoverCommand : ChatCommand
{
    private CaveGameWorld _gameWorld;
    
    public DiscoverCommand(CaveGameWorld gameWorld) : base("discover", "Discover all blocks that are not visible yet.", "discover")
    {
        _gameWorld = gameWorld;
    }

    public override Task ExecuteCommand(ICommandSender sender, string fullCommand, string[] args)
    {
        sender.SendMessage("Discovering all blocks...");
        _gameWorld.DiscoverAll();

        return Task.CompletedTask;
    }
}