using PixelPilot.ChatCommands;
using PixelPilot.ChatCommands.Commands;
using PwWorldGen.App.Services;

namespace PwWorldGen.App.Commands;

public class GenerateCommand : ChatCommand
{
    private PwBot _bot;
    
    public GenerateCommand(PwBot bot) : base("generate", "Generate and place a world", "generate")
    {
        _bot = bot;
        IsAsync = true;
    }

    public override async Task ExecuteCommand(ICommandSender sender, string fullCommand, string[] args)
    {
        sender.SendMessage("Generating...");
        await _bot.Generate();
    }
}