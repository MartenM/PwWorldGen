using System.Drawing;
using PixelPilot.Client.Players.Basic;
using PixelWalker.Networking.Protobuf.WorldPackets;
using PwWorldGen.App.Domain.Models;

namespace PwWorldGen.App.Services;

public class CavePlayer : Player
{
    public CaveGameProfile Profile { get; set; }
    
    public CavePlayer(PlayerJoinedPacket packet) : base(packet)
    {
        
    }
}