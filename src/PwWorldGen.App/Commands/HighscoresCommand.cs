using Microsoft.EntityFrameworkCore;
using PixelPilot.ChatCommands;
using PixelPilot.ChatCommands.Commands;
using PwWorldGen.App.Domain;

namespace PwWorldGen.App.Commands;

public class HighscoresCommand : ChatCommand
{
    private const int MaxMessageLength = 120;

    private readonly IDbContextFactory<CaveGameContext> _contextFactory;

    public HighscoresCommand(IDbContextFactory<CaveGameContext> contextFactory) : base("highscores", "Show the top 10 players by wins", null)
    {
        _contextFactory = contextFactory;
        IsAsync = true;
    }

    public override async Task ExecuteCommand(ICommandSender sender, string fullCommand, string[] args)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var top = await context.Profiles
            .Where(p => p.Wins > 0)
            .OrderByDescending(p => p.Wins)
            .ThenByDescending(p => p.PracticeWins)
            .ThenBy(p => p.CreatedAt)
            .Take(10)
            .Select(p => new { p.Username, p.Wins })
            .ToListAsync();

        if (top.Count == 0)
        {
            sender.SendMessage("Nobody has won a game yet!");
            return;
        }

        sender.SendMessage("Top 10 highscores:");

        // Group entries into as few chat messages as possible without exceeding the chat length limit.
        var entries = top.Select((p, i) => $"{i + 1}. {p.Username} ({p.Wins})");
        var line = "";
        foreach (var entry in entries)
        {
            var candidate = line.Length == 0 ? entry : $"{line}, {entry}";
            if (candidate.Length > MaxMessageLength && line.Length > 0)
            {
                sender.SendMessage(line);
                line = entry;
            }
            else
            {
                line = candidate;
            }
        }

        if (line.Length > 0)
        {
            sender.SendMessage(line);
        }
    }
}
