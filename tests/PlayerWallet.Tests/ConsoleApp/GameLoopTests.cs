using Microsoft.Extensions.Logging.Abstractions;
using PlayerWallet.ConsoleApp;
using PlayerWallet.Core.Betting;
using PlayerWallet.Core.Games;
using PlayerWallet.Core.Wallets;
using PlayerWallet.Tests.Betting;
using PlayerWallet.Tests.Games;

namespace PlayerWallet.Tests.ConsoleApp;

public class GameLoopTests
{
    private static readonly GameRules _rules = new(
        Money.From(1m),
        Money.From(10m),
        [
            new OutcomeBand("Loss", 50, 0m, 0m),
            new OutcomeBand("SmallWin", 40, 0m, 2m),
            new OutcomeBand("BigWin", 10, 2m, 10m)
        ]);

    [Fact]
    public void A_full_session_shows_the_expected_text()
    {
        // Each win is (band draw, multiplier). The loss has no second draw.
        var random = new ScriptedRandomSource(90, 707, 50, 119, 50, 166, 50, 153, 0);

        string output = Play(
            new SlotGame(_rules, random),
            "deposit 10", "bet 5", "bet 10", "bet 10", "bet 10", "bet 10", "withdraw 44.00", "exit");

        AssertText(
            """
            Please, submit action:
            Your deposit of $10 was successful. Your current balance is: $10

            Please, submit action:
            Congrats - you won $35.35! Your current balance is: $40.35

            Please, submit action:
            Congrats - you won $11.90! Your current balance is: $42.25

            Please, submit action:
            Congrats - you won $16.60! Your current balance is: $48.85

            Please, submit action:
            Congrats - you won $15.30! Your current balance is: $54.15

            Please, submit action:
            No luck this time! Your current balance is: $44.15

            Please, submit action:
            Your withdrawal of $44.00 was successful. Your current balance is: $0.15

            Please, submit action:
            Thank you for playing! Hope to see you again soon.

            Press any key to exit.

            """,
            output);
    }

    [Fact]
    public void Two_equal_commands_are_two_operations()
    {
        string output = Play(new FakeGame(), "deposit 10", "deposit 10");

        Assert.Contains("Your current balance is: $20", output);
    }

    [Fact]
    public void The_end_of_the_input_is_the_same_as_exit()
    {
        Assert.Equal(Play(new FakeGame(), "exit"), Play(new FakeGame()));
    }

    [Theory]
    [InlineData("withdraw 4", "Insufficient funds. Your current balance is: $3")]
    [InlineData("bet 4", "Insufficient funds. Your current balance is: $3")]
    [InlineData("bet 11", "Bets must be between $1 and $10. Your current balance is: $3")]
    [InlineData("bet -1", "Invalid amount. Enter a positive number with at most two decimals, for example 10 or 10.50.")]
    [InlineData("balance", "Unknown command. Use: deposit <amount>, withdraw <amount>, bet <amount> or exit.")]
    public void A_rejected_command_shows_why(string command, string expected)
    {
        string output = Play(new FakeGame(), "deposit 3", command);

        Assert.Contains(expected, output);
    }

    [Fact]
    public void A_failed_round_returns_the_bet_and_the_session_goes_on()
    {
        var game = new FakeGame { Failure = new InvalidOperationException("boom") };

        string output = Play(game, "deposit 10", "bet 5", "withdraw 10");

        Assert.Contains("The round was cancelled and your bet was returned. Your current balance is: $10", output);
        Assert.Contains("Your withdrawal of $10 was successful. Your current balance is: $0", output);
        Assert.DoesNotContain("boom", output);
    }

    [Fact]
    public void A_deposit_above_the_maximum_is_rejected_and_the_session_goes_on()
    {
        string maximum = Money.MaxValue.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);

        string output = Play(new FakeGame(), "deposit 10", $"deposit {maximum}", "withdraw 10");

        Assert.Contains("The deposit is too large. Your current balance is: $10", output);
        Assert.Contains("Your withdrawal of $10 was successful. Your current balance is: $0", output);
    }

    private static string Play(IGame game, params string[] commands)
    {
        var wallet = new Wallet(TimeProvider.System);
        var betting = new BettingService(wallet, game, _rules);
        var loop = new GameLoop(wallet, betting, _rules, NullLogger<GameLoop>.Instance);
        using var input = new StringReader(string.Join('\n', commands));
        using var output = new StringWriter();

        loop.Run(input, output);

        return output.ToString();
    }

    // The line ending depends on the system and on the checkout.
    private static void AssertText(string expected, string actual)
    {
        Assert.Equal(expected.ReplaceLineEndings("\n"), actual.ReplaceLineEndings("\n"));
    }
}
