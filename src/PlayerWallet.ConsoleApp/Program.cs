using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PlayerWallet.ConsoleApp;
using PlayerWallet.Core.Betting;
using PlayerWallet.Core.Games;
using PlayerWallet.Core.Wallets;

HostApplicationBuilder builder;
GameRules rules;

// The settings file is next to the program, not in the folder of the caller.
string settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");

if (!File.Exists(settingsPath))
{
    Console.Error.WriteLine($"Invalid configuration: The settings file was not found: {settingsPath}.");
    return 1;
}

try
{
    builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
    {
        Args = args,
        ContentRootPath = AppContext.BaseDirectory
    });

    rules = GameSettings.LoadRules(builder.Configuration);
}
catch (Exception exception)
{
    Console.Error.WriteLine($"Invalid configuration: {exception.Message}");
    return 1;
}

// Logs go to stderr, so the text for the player stays clean.
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Logging.SetMinimumLevel(LogLevel.Warning);

builder.Services.AddSingleton(rules);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IRandomSource, CryptoRandomSource>();
builder.Services.AddSingleton<IGame, SlotGame>();
builder.Services.AddSingleton<Wallet>();
builder.Services.AddSingleton<BettingService>();
builder.Services.AddSingleton<GameLoop>();

// Disposing the host writes the pending logs.
using (IHost host = builder.Build())
{
    host.Services.GetRequiredService<GameLoop>().Run(Console.In, Console.Out);
}

// With redirected input there is no key to wait for.
if (!Console.IsInputRedirected)
{
    _ = Console.ReadKey(intercept: true);
}

return 0;
