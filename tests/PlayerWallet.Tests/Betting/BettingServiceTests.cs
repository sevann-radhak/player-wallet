using PlayerWallet.Core.Betting;
using PlayerWallet.Core.Games;
using PlayerWallet.Core.Wallets;

namespace PlayerWallet.Tests.Betting;

public class BettingServiceTests
{
    private readonly Wallet _wallet = new(TimeProvider.System);
    private readonly FakeGame _game = new();
    private readonly BettingService _betting;

    public BettingServiceTests()
    {
        var rules = new GameRules(Money.From(1m), Money.From(10m), [new OutcomeBand("Loss", 1, 0m, 0m)]);
        _betting = new BettingService(_wallet, _game, rules);
    }

    [Theory]
    [InlineData(12, 18)]
    [InlineData(0, 6)]
    public void The_new_balance_is_old_minus_bet_plus_win(int win, int expectedBalance)
    {
        Deposit(10m);
        _game.Win = Money.From(win);

        RoundResult result = _betting.PlayRound(Guid.NewGuid(), Money.From(4m));

        Assert.Equal(new RoundResult(RoundStatus.Completed, Money.From(win), Money.From(expectedBalance)), result);
        Assert.Equal(Money.From(expectedBalance), _wallet.Balance);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public void The_bet_limits_are_valid_bets(int bet)
    {
        Deposit(10m);

        RoundResult result = _betting.PlayRound(Guid.NewGuid(), Money.From(bet));

        Assert.Equal(RoundStatus.Completed, result.Status);
    }

    [Theory]
    [InlineData("0.99")]
    [InlineData("10.01")]
    public void A_bet_out_of_limits_changes_nothing(string bet)
    {
        Deposit(20m);

        RoundResult result = _betting.PlayRound(
            Guid.NewGuid(), Money.From(decimal.Parse(bet, System.Globalization.CultureInfo.InvariantCulture)));

        Assert.Equal(new RoundResult(RoundStatus.BetOutOfLimits, Money.Zero, Money.From(20m)), result);
        Assert.Equal(0, _game.Plays);
        _ = Assert.Single(_wallet.Transactions);
    }

    [Fact]
    public void A_bet_above_the_balance_is_rejected_and_the_game_does_not_run()
    {
        Deposit(3m);

        RoundResult result = _betting.PlayRound(Guid.NewGuid(), Money.From(4m));

        var expected = new RoundResult(
            RoundStatus.Rejected, Money.Zero, Money.From(3m), WalletError.InsufficientFunds);
        Assert.Equal(expected, result);
        Assert.Equal(0, _game.Plays);
    }

    [Fact]
    public void A_game_failure_returns_the_bet_and_throws_the_same_exception()
    {
        Deposit(10m);
        _game.Failure = new InvalidOperationException("boom");

        InvalidOperationException thrown = Assert.Throws<InvalidOperationException>(
            () => _betting.PlayRound(Guid.NewGuid(), Money.From(4m)));

        Assert.Same(_game.Failure, thrown);
        Assert.Equal(Money.From(10m), _wallet.Balance);
        Assert.Equal(TransactionType.Refund, _wallet.Transactions[^1].Type);
    }

    [Fact]
    public void A_settlement_failure_returns_the_bet()
    {
        _ = _wallet.Deposit(Guid.NewGuid(), Money.MaxValue);
        _game.Win = Money.From(2m);

        _ = Assert.Throws<OverflowException>(() => _betting.PlayRound(Guid.NewGuid(), Money.From(1m)));

        Assert.Equal(Money.MaxValue, _wallet.Balance);
    }

    [Fact]
    public void A_repeated_round_returns_the_first_result()
    {
        Deposit(10m);
        var roundId = Guid.NewGuid();
        RoundResult first = _betting.PlayRound(roundId, Money.From(4m));
        _game.Win = Money.From(40m);

        RoundResult second = _betting.PlayRound(roundId, Money.From(4m));

        Assert.Equal(first, second);
        Assert.Equal(Money.From(6m), _wallet.Balance);
    }

    [Fact]
    public void A_repeated_round_does_not_play_again()
    {
        Deposit(10m);
        var roundId = Guid.NewGuid();
        RoundResult first = _betting.PlayRound(roundId, Money.From(4m));
        _game.Failure = new InvalidOperationException("boom");

        RoundResult second = _betting.PlayRound(roundId, Money.From(4m));

        Assert.Equal(first, second);
        Assert.Equal(1, _game.Plays);
    }

    [Fact]
    public void A_repeated_round_cannot_win_after_a_refund()
    {
        Deposit(10m);
        var roundId = Guid.NewGuid();
        _game.Failure = new InvalidOperationException("boom");
        _ = Assert.Throws<InvalidOperationException>(() => _betting.PlayRound(roundId, Money.From(4m)));
        _game.Failure = null;
        _game.Win = Money.From(40m);

        RoundResult result = _betting.PlayRound(roundId, Money.From(4m));

        Assert.Equal(new RoundResult(RoundStatus.Refunded, Money.Zero, Money.From(10m)), result);
        Assert.Equal(Money.From(10m), _wallet.Balance);
    }

    [Fact]
    public void The_same_round_with_another_bet_is_a_conflict()
    {
        Deposit(10m);
        var roundId = Guid.NewGuid();
        _ = _betting.PlayRound(roundId, Money.From(4m));

        RoundResult result = _betting.PlayRound(roundId, Money.From(5m));

        Assert.Equal(WalletError.OperationConflict, result.Error);
        Assert.Equal(Money.From(6m), _wallet.Balance);
    }

    private void Deposit(decimal amount)
    {
        _ = _wallet.Deposit(Guid.NewGuid(), Money.From(amount));
    }
}
