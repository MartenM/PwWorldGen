using PixelPilot.ChatCommands;
using PixelPilot.ChatCommands.Commands;
using PwWorldGen.App.CaveGame;

namespace PwWorldGen.App.Commands;

public class StopCommand : ChatCommand
{
    private GameLoopWatcher _gameLoopWatcher;
    
    public StopCommand(GameLoopWatcher gameLoopWatcher) : base("stop", "Stops the game.", "stop")
    {
        _gameLoopWatcher = gameLoopWatcher;
    }

    public override Task ExecuteCommand(ICommandSender sender, string fullCommand, string[] args)
    {
        sender.SendMessage("Stopping...");
        _gameLoopWatcher.Stop();
        return Task.CompletedTask;
    }
}