using PixelPilot.ChatCommands;
using PixelPilot.ChatCommands.Commands;
using PwWorldGen.App.CaveGame;

namespace PwWorldGen.App.Commands;

public class SingleCaveGameCommand : ChatCommand
{
    private CaveGameInstance _caveGameInstance;
    
    public SingleCaveGameCommand(CaveGameInstance instance) : base("single", "single cave game", "single")
    {
        _caveGameInstance = instance;
    }

    public override async Task ExecuteCommand(ICommandSender sender, string fullCommand, string[] args)
    {
        sender.SendMessage("Starting single game of cave game.");
        await _caveGameInstance.StartRound();
    }
}