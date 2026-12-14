using Microsoft.Extensions.Configuration;
using PlayerWallet.ConsoleApp;
using PlayerWallet.Core.Games;
using PlayerWallet.Core.Wallets;

namespace PlayerWallet.Tests.ConsoleApp;

public class GameSettingsTests
{
    [Fact]
    public void The_shipped_configuration_has_the_expected_rules()
    {
        GameRules rules = GameSettings.LoadRules(ShippedConfiguration().Build());

        Assert.Equal(Money.From(1m), rules.MinBet);
        Assert.Equal(Money.From(10m), rules.MaxBet);
        Assert.Equal(
            [(50, 0, 0), (40, 0, 200), (10, 200, 1000)],
            rules.Bands.Select(band => (band.Weight, band.MinHundredths, band.MaxHundredths)));
    }

    [Fact]
    public void A_misspelled_key_in_an_outcome_is_rejected()
    {
        IConfiguration configuration = ShippedConfiguration()
            .AddInMemoryCollection([new("Game:Outcomes:1:MaxMultiplyer", "2")])
            .Build();

        _ = Assert.Throws<InvalidOperationException>(() => GameSettings.LoadRules(configuration));
    }

    private static IConfigurationBuilder ShippedConfiguration()
    {
        return new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json");
    }
}
