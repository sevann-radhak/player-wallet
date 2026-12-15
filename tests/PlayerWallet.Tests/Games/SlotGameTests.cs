using System.Globalization;
using PlayerWallet.Core.Games;
using PlayerWallet.Core.Wallets;

namespace PlayerWallet.Tests.Games;

public class SlotGameTests
{
    private static readonly GameRules _rules = new(
        Money.From(1m),
        Money.From(10m),
        [
            new OutcomeBand("Loss", 50, 0m, 0m),
            new OutcomeBand("SmallWin", 40, 0m, 2m),
            new OutcomeBand("BigWin", 10, 2m, 10m)
        ]);

    [Theory]
    [InlineData(0)]
    [InlineData(49)]
    public void A_loss_wins_nothing_and_needs_one_draw(int bandDraw)
    {
        var random = new ScriptedRandomSource(bandDraw);

        Money win = new SlotGame(_rules, random).Play(Money.From(10m));

        Assert.Equal(Money.Zero, win);
        Assert.Equal(0, random.Remaining);
    }

    [Theory]
    [InlineData(50, 1, "0.10")]
    [InlineData(89, 200, "20.00")]
    [InlineData(90, 201, "20.10")]
    [InlineData(99, 1000, "100.00")]
    public void A_win_uses_the_band_and_the_multiplier(int bandDraw, int hundredths, string expected)
    {
        var random = new ScriptedRandomSource(bandDraw, hundredths);

        Money win = new SlotGame(_rules, random).Play(Money.From(10m));

        Assert.Equal(Money.From(decimal.Parse(expected, CultureInfo.InvariantCulture)), win);
        Assert.Equal(0, random.Remaining);
    }

    [Theory]
    [InlineData(0, 2, "0.10")]
    [InlineData(2, 10, "20.10")]
    public void The_minimum_multiplier_is_excluded(int min, int max, string expected)
    {
        var rules = new GameRules(Money.From(1m), Money.From(10m), [new OutcomeBand("Win", 1, min, max)]);

        Money win = new SlotGame(rules, new LowestRandomSource()).Play(Money.From(10m));

        Assert.Equal(Money.From(decimal.Parse(expected, CultureInfo.InvariantCulture)), win);
    }

    [Fact]
    public void The_results_follow_the_table()
    {
        const int Rounds = 100_000;
        var game = new SlotGame(_rules, new SeededRandomSource(12345));
        var bet = Money.From(10m);
        int losses = 0, smallWins = 0, bigWins = 0;

        for (int round = 0; round < Rounds; round++)
        {
            decimal win = game.Play(bet).Value;

            if (win == 0)
            {
                losses++;
            }
            else if (win <= 20)
            {
                smallWins++;
            }
            else
            {
                Assert.InRange(win, 20.10m, 100m);
                bigWins++;
            }
        }

        // One point of 100,000 rounds is 1,000 rounds.
        Assert.InRange(losses, 49_000, 51_000);
        Assert.InRange(smallWins, 39_000, 41_000);
        Assert.InRange(bigWins, 9_000, 11_000);
    }

    [Fact]
    public void The_production_source_returns_every_number_of_the_range()
    {
        var random = new CryptoRandomSource();
        var seen = new HashSet<int>();

        for (int i = 0; i < 1_000; i++)
        {
            seen.Add(random.Next(3, 6));
        }

        Assert.Equal([3, 4, 5], seen.Order());
    }

    // Always the lowest number that the game accepts.
    private sealed class LowestRandomSource : IRandomSource
    {
        public int Next(int minInclusive, int maxExclusive)
        {
            return minInclusive;
        }
    }

    // Seeded, so the distribution test gives the same result on each run.
    private sealed class SeededRandomSource(int seed) : IRandomSource
    {
        private readonly Random _random = new(seed);

        public int Next(int minInclusive, int maxExclusive)
        {
            return _random.Next(minInclusive, maxExclusive);
        }
    }
}
