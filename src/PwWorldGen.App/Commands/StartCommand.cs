using PixelPilot.ChatCommands;
using PixelPilot.ChatCommands.Commands;
using PwWorldGen.App.CaveGame;

namespace PwWorldGen.App.Commands;

public class StartCommand : ChatCommand
{
    private GameLoopWatcher _gameLoopWatcher;
    
    public StartCommand(GameLoopWatcher gameLoopWatcher) : base("start", "Start the cave game", "start")
    {
        _gameLoopWatcher = gameLoopWatcher;
    }

    public override Task ExecuteCommand(ICommandSender sender, string fullCommand, string[] args)
    {
        sender.SendMessage("Starting....");
        _gameLoopWatcher.Start();
        return Task.CompletedTask;
    }
}