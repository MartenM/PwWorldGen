using System.Windows.Input;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using PixelPilot.ChatCommands;
using PixelPilot.ChatCommands.Commands;
using PixelPilot.Client;
using PixelPilot.Client.Abstract;
using PixelPilot.Client.Players.Basic;
using PixelPilot.Client.World;
using PwWorldGen.App.CaveGame;
using PwWorldGen.App.Commands;
using PwWorldGen.App.Commands.Sender;
using PwWorldGen.App.Options;
using PwWorldGen.App.Services;
using PwWorldGen.App.Services.Generator;
using PwWorldGen.App.Services.Hosted;

var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddJsonFile("appsettings.local.json", optional: true);

builder.Services.AddOptions<BotOptions>()
    .Bind(builder.Configuration);

// Wiring service
builder.Services.AddSingleton<PwBot>();

// PixelPilot Services
builder.Services.AddSingleton<IPixelPilotClient, PixelPilotClient>(provider => provider.GetRequiredService<PixelPilotClient>());
builder.Services.AddSingleton<PixelPilotClient>((provider) =>
{
    var options = provider.GetRequiredService<IOptions<BotOptions>>();
    var client = PixelPilotClient.Builder()
        .SetEmail(options.Value.Email)
        .SetPassword(options.Value.Password)
        .SetPrefix("[Cave] ")
        .Build();

    return client;
});

builder.Services.AddSingleton<PlayerManager>();
builder.Services.AddSingleton<PixelWorld>();
builder.Services.AddSingleton<CommandManager, CustomCommandManager>(sp =>
{
    var manager = new CustomCommandManager(sp.GetRequiredService<PixelPilotClient>(), sp.GetRequiredService<PlayerManager>());
    manager.AddHelpCommand();
    
    var commands = sp.GetServices<ChatCommand>();
    foreach (var command in commands)
    {
        manager.AddCommand(command);
    }
    
    return manager;
});
builder.Services.AddSingleton<ChatCommand, GenerateCommand>();
builder.Services.AddSingleton<ChatCommand, SingleCaveGameCommand>();
builder.Services.AddSingleton<ChatCommand, StartCommand>();
builder.Services.AddSingleton<ChatCommand, StopCommand>();
builder.Services.AddSingleton<ChatCommand, WorldUpdateCommand>();
builder.Services.AddSingleton<ChatCommand, DiscoverCommand>();

// Game related services.
builder.Services.AddSingleton<GameLoopWatcher>();
builder.Services.AddSingleton<CaveGameInstance>();
builder.Services.AddSingleton<CaveGameWorld>();

builder.Services.AddSingleton<WorldGeneratorService>();

// Host
builder.Services.AddHostedService<ApplicationHost>();

var app = builder.Build();
await app.RunAsync();