using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PixelPilot.ChatCommands;

namespace PwWorldGen.App.Services.Hosted;

public class ApplicationHost : IHostedService
{
    private readonly PwBot _bot;
    private ILogger<ApplicationHost> _logger;
    private CommandManager _commandManager;

    public ApplicationHost(PwBot bot, CommandManager commandManager, ILogger<ApplicationHost> logger)
    {
        _bot = bot;
        _commandManager = commandManager;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting application... Total commands: {CommandCount}", _commandManager.ChatCommands.Count);
        await _bot.Start();
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _bot.Stop();
    }
}