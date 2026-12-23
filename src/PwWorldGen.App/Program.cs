using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PixelPilot.ChatCommands;
using PixelPilot.ChatCommands.Commands;
using PixelPilot.Client;
using PixelPilot.Client.Abstract;
using PixelPilot.Client.Players;
using PixelPilot.Client.Players.Basic;
using PixelPilot.Client.World;
using PwWorldGen.App.CaveGame;
using PwWorldGen.App.Commands;
using PwWorldGen.App.Commands.Sender;
using PwWorldGen.App.Domain;
using PwWorldGen.App.Options;
using PwWorldGen.App.Services;
using PwWorldGen.App.Services.Generator;
using PwWorldGen.App.Services.Hosted;

var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddJsonFile("appsettings.local.json", optional: true);

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
});

builder.Services.AddOptions<BotOptions>()
    .Bind(builder.Configuration);

// Infra
builder.Services.AddDbContextFactory<CaveGameContext>(options =>
{
    var folder = Environment.CurrentDirectory;
    var dbPath = Path.Join(folder, "cave-game.db");
    
    options.UseSqlite($"Data Source={dbPath};");
});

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
        .SetPrefix("[🤖] ")
        .Build();

    return client;
});

builder.Services.AddSingleton<CaveGamePlayerManager>();
builder.Services.AddSingleton<PixelWorld>();
builder.Services.AddSingleton<CustomCommandManager>(sp =>
{
    var manager = new CustomCommandManager(sp.GetRequiredService<PixelPilotClient>(), sp.GetRequiredService<CaveGamePlayerManager>());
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
builder.Services.AddSingleton<ChatCommand, WinsCommand>();
builder.Services.AddSingleton<ChatCommand, HighscoresCommand>();

// Game related services.
builder.Services.AddSingleton<GameLoopWatcher>();
builder.Services.AddSingleton<CaveGameInstance>();
builder.Services.AddSingleton<CaveGameWorld>();
builder.Services.AddSingleton<CaveWorldBuilder>();

builder.Services.AddSingleton<WorldGeneratorService>();

// Host
builder.Services.AddHostedService<ApplicationHost>();

var app = builder.Build();
await app.RunAsync();