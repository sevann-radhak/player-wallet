using System.Globalization;
using PlayerWallet.Core.Games;
using PlayerWallet.Core.Wallets;

namespace PlayerWallet.Tests.Games;

public class GameRulesTests
{
    private static readonly OutcomeBand _loss = new("Loss", 50, 0m, 0m);
    private static readonly OutcomeBand _win = new("Win", 50, 0m, 2m);

    [Fact]
    public void Keeps_the_limits_and_the_total_weight()
    {
        var rules = new GameRules(Money.From(1m), Money.From(10m), [_loss, _win]);

        Assert.Equal(Money.From(1m), rules.MinBet);
        Assert.Equal(Money.From(10m), rules.MaxBet);
        Assert.Equal(100, rules.TotalWeight);
        Assert.Equal([_loss, _win], rules.Bands);
    }

    [Fact]
    public void Later_changes_of_the_source_list_have_no_effect()
    {
        List<OutcomeBand> bands = [_loss];
        var rules = new GameRules(Money.From(1m), Money.From(10m), bands);

        bands.Add(_win);

        _ = Assert.Single(rules.Bands);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(5, 4)]
    public void Rejects_invalid_bet_limits(int minBet, int maxBet)
    {
        _ = Assert.Throws<ArgumentException>(
            () => new GameRules(Money.From(minBet), Money.From(maxBet), [_loss]));
    }

    [Fact]
    public void Rejects_an_empty_outcome_table()
    {
        _ = Assert.Throws<ArgumentException>(() => new GameRules(Money.From(1m), Money.From(10m), []));
    }

    [Fact]
    public void Rejects_weights_that_do_not_fit_in_an_int()
    {
        var huge = new OutcomeBand("Huge", int.MaxValue, 0m, 0m);

        _ = Assert.Throws<ArgumentException>(
            () => new GameRules(Money.From(1m), Money.From(10m), [huge, _loss]));
    }

    [Fact]
    public void A_band_stores_the_multipliers_in_hundredths()
    {
        var band = new OutcomeBand("BigWin", 10, 2m, 7.07m);

        Assert.Equal(200, band.MinHundredths);
        Assert.Equal(707, band.MaxHundredths);
    }

    [Theory]
    [InlineData("", 1, "0", "1")]
    [InlineData("Band", 0, "0", "1")]
    [InlineData("Band", 1, "-1", "1")]
    [InlineData("Band", 1, "2", "1")]
    [InlineData("Band", 1, "0", "1.005")]
    [InlineData("Band", 1, "0", "100000000")]
    public void Rejects_an_invalid_band(string name, int weight, string min, string max)
    {
        _ = Assert.ThrowsAny<ArgumentException>(
            () => new OutcomeBand(name, weight, Parse(min), Parse(max)));
    }

    [Theory]
    [InlineData(0, "0", "1")]
    [InlineData(1, "-1", "1")]
    [InlineData(1, "2", "1")]
    public void A_band_error_names_the_outcome(int weight, string min, string max)
    {
        ArgumentException error = Assert.ThrowsAny<ArgumentException>(
            () => new OutcomeBand("BigWin", weight, Parse(min), Parse(max)));

        Assert.Contains("BigWin", error.Message);
    }

    private static decimal Parse(string value)
    {
        return decimal.Parse(value, CultureInfo.InvariantCulture);
    }
}
