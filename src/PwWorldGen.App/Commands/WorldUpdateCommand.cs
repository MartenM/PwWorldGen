using PixelPilot.ChatCommands;
using PixelPilot.ChatCommands.Commands;
using PwWorldGen.App.CaveGame;

namespace PwWorldGen.App.Commands;

public class WorldUpdateCommand : ChatCommand
{
    private CaveGameWorld _caveGameWorld;

    public WorldUpdateCommand(CaveGameWorld caveGameWorld) : base("update", "Execute a world tick", "dev")
    {
        _caveGameWorld = caveGameWorld;
        IsAsync = true;
    }

    public override async Task ExecuteCommand(ICommandSender sender, string fullCommand, string[] args)
    {
        if (args.Length < 2)
        {
            sender.SendMessage("<ticks> <delay>");
        }
        
        int ticks = int.Parse(args[0]);
        int delay = int.Parse(args[1]);

        for (int i = 0; i < ticks; i++)
        {
            _caveGameWorld.Simulate();
            await Task.Delay(delay);
        }
    }
}