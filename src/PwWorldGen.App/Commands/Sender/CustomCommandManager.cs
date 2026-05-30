using PixelPilot.ChatCommands;
using PixelPilot.Client;
using PixelPilot.Client.Players;
using PixelPilot.Client.Players.Basic;

namespace PwWorldGen.App.Commands.Sender;

public class CustomCommandManager : CommandManager
{
    private PixelPilotClient _client;
    
    public CustomCommandManager(PixelPilotClient client, PixelPlayerManager<Player> pixelPlayerManager) : base(client, pixelPlayerManager)
    {
        _client = client;
    }

    protected override ICommandSender CreateSender(Player player, string prefixUsed)
    {
        return new CustomSender(player, _client, prefixUsed);
    }

    class CustomSender : CommandSender
    {
        public CustomSender(IPixelPlayer player, PixelPilotClient client, string prefixUsed) : base(player, client, prefixUsed)
        {
            
        }

        public override bool HasPermission(string? permission)
        {
            if (Player.Username == "MARTEN") return true;
            return false;
        }
    }
}