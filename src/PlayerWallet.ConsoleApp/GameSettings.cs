using Microsoft.Extensions.Configuration;
using PlayerWallet.Core.Games;
using PlayerWallet.Core.Wallets;

namespace PlayerWallet.ConsoleApp;

/// <summary>
/// The "Game" section of the configuration. It has no default values: they live only in appsettings.json,
/// because the binder adds to a list that already has items.
/// </summary>
public sealed class GameSettings
{
    public decimal MinBet { get; set; }

    public decimal MaxBet { get; set; }

    public List<OutcomeSettings> Outcomes { get; set; } = [];

    /// <summary>Reads the "Game" section. Throws if a key is unknown or the values are not valid rules.</summary>
    public static GameRules LoadRules(IConfiguration configuration)
    {
        // Without this option, a misspelled key is ignored and the odds change in silence.
        GameSettings settings = configuration.GetSection("Game")
            .Get<GameSettings>(options => options.ErrorOnUnknownConfiguration = true) ?? new GameSettings();

        return settings.ToRules();
    }

    /// <summary>Throws <see cref="ArgumentException"/> if the values are not valid rules.</summary>
    public GameRules ToRules()
    {
        return new GameRules(
            Money.From(MinBet),
            Money.From(MaxBet),
            Outcomes.Select(outcome => new OutcomeBand(
                outcome.Name, outcome.Weight, outcome.MinMultiplier, outcome.MaxMultiplier)));
    }
}

public sealed class OutcomeSettings
{
    public string Name { get; set; } = "";

    public int Weight { get; set; }

    public decimal MinMultiplier { get; set; }

    public decimal MaxMultiplier { get; set; }
}
