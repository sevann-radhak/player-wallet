using PlayerWallet.Core.Wallets;

namespace PlayerWallet.Tests.Wallets;

public class WalletTests
{
    private static readonly DateTimeOffset _now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly Wallet _wallet = new(new FixedTimeProvider(_now));

    [Fact]
    public void Starts_empty()
    {
        Assert.Equal(Money.Zero, _wallet.Balance);
        Assert.Empty(_wallet.Transactions);
    }

    [Fact]
    public void Deposit_adds_to_the_balance_and_is_recorded()
    {
        var id = Guid.NewGuid();

        Result<WalletTransaction> result = _wallet.Deposit(id, Money.From(10m));

        var expected = new WalletTransaction(id, TransactionType.Deposit, Money.From(10m), Money.From(10m), _now);
        Assert.Equal(expected, result.Value);
        Assert.Equal(expected, Assert.Single(_wallet.Transactions));
        Assert.Equal(Money.From(10m), _wallet.Balance);
    }

    [Fact]
    public void Withdraw_takes_from_the_balance()
    {
        Deposit(10m);

        Result<WalletTransaction> result = _wallet.Withdraw(Guid.NewGuid(), Money.From(4.50m));

        Assert.Equal(TransactionType.Withdrawal, result.Value.Type);
        Assert.Equal(Money.From(5.50m), result.Value.BalanceAfter);
        Assert.Equal(Money.From(5.50m), _wallet.Balance);
    }

    [Fact]
    public void Withdraw_of_the_full_balance_leaves_zero()
    {
        Deposit(10m);

        Result<WalletTransaction> result = _wallet.Withdraw(Guid.NewGuid(), Money.From(10m));

        Assert.True(result.IsSuccess);
        Assert.Equal(Money.Zero, _wallet.Balance);
    }

    [Fact]
    public void Withdraw_above_the_balance_is_rejected()
    {
        Deposit(10m);

        Result<WalletTransaction> result = _wallet.Withdraw(Guid.NewGuid(), Money.From(10.01m));

        Assert.Equal(WalletError.InsufficientFunds, result.Error);
        Assert.Equal(Money.From(10m), _wallet.Balance);
        _ = Assert.Single(_wallet.Transactions);
    }

    [Fact]
    public void A_zero_amount_is_rejected()
    {
        Assert.Equal(WalletError.InvalidAmount, _wallet.Deposit(Guid.NewGuid(), Money.Zero).Error);
        Assert.Equal(WalletError.InvalidAmount, _wallet.Withdraw(Guid.NewGuid(), Money.Zero).Error);
        Assert.Empty(_wallet.Transactions);
    }

    [Fact]
    public void A_repeated_operation_returns_the_first_transaction()
    {
        var id = Guid.NewGuid();
        Result<WalletTransaction> first = _wallet.Deposit(id, Money.From(10m));

        Result<WalletTransaction> second = _wallet.Deposit(id, Money.From(10m));

        Assert.Same(first.Value, second.Value);
        Assert.Equal(Money.From(10m), _wallet.Balance);
        _ = Assert.Single(_wallet.Transactions);
    }

    [Fact]
    public void A_repeated_withdrawal_succeeds_when_no_funds_remain()
    {
        Deposit(10m);
        var id = Guid.NewGuid();
        Result<WalletTransaction> first = _wallet.Withdraw(id, Money.From(10m));

        Result<WalletTransaction> second = _wallet.Withdraw(id, Money.From(10m));

        Assert.Same(first.Value, second.Value);
        Assert.Equal(Money.Zero, _wallet.Balance);
    }

    [Fact]
    public void The_same_id_with_other_data_is_a_conflict()
    {
        var id = Guid.NewGuid();
        _ = _wallet.Deposit(id, Money.From(10m));

        Assert.Equal(WalletError.OperationConflict, _wallet.Deposit(id, Money.From(11m)).Error);
        Assert.Equal(WalletError.OperationConflict, _wallet.Withdraw(id, Money.From(10m)).Error);
        Assert.Equal(Money.From(10m), _wallet.Balance);
    }

    [Fact]
    public void A_rejected_operation_can_be_sent_again()
    {
        var id = Guid.NewGuid();
        _ = _wallet.Withdraw(id, Money.From(5m));
        Deposit(5m);

        Result<WalletTransaction> result = _wallet.Withdraw(id, Money.From(5m));

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void A_deposit_above_the_maximum_changes_nothing()
    {
        _ = _wallet.Deposit(Guid.NewGuid(), Money.MaxValue);

        _ = Assert.Throws<OverflowException>(() => _wallet.Deposit(Guid.NewGuid(), Money.From(0.01m)));
        Assert.Equal(Money.MaxValue, _wallet.Balance);
        _ = Assert.Single(_wallet.Transactions);
    }

    [Fact]
    public void The_history_is_a_copy()
    {
        IReadOnlyList<WalletTransaction> history = _wallet.Transactions;

        Deposit(10m);

        Assert.Empty(history);
    }

    [Fact]
    public void Parallel_withdrawals_never_spend_more_than_the_balance()
    {
        Deposit(100m);
        int accepted = 0;

        _ = Parallel.For(0, 1_000, _ =>
        {
            if (_wallet.Withdraw(Guid.NewGuid(), Money.From(1m)).IsSuccess)
            {
                _ = Interlocked.Increment(ref accepted);
            }
        });

        Assert.Equal(100, accepted);
        Assert.Equal(Money.Zero, _wallet.Balance);
        Assert.Equal(101, _wallet.Transactions.Count);
    }

    [Fact]
    public void Parallel_repeats_of_one_operation_have_one_effect()
    {
        var id = Guid.NewGuid();

        _ = Parallel.For(0, 1_000, _ => _wallet.Deposit(id, Money.From(10m)));

        Assert.Equal(Money.From(10m), _wallet.Balance);
        _ = Assert.Single(_wallet.Transactions);
    }

    [Fact]
    public void PlaceBet_takes_the_money_before_the_outcome()
    {
        Deposit(10m);

        Result<WalletTransaction> result = _wallet.PlaceBet(Guid.NewGuid(), Money.From(4m));

        Assert.Equal(TransactionType.Bet, result.Value.Type);
        Assert.Equal(Money.From(6m), _wallet.Balance);
    }

    [Fact]
    public void A_bet_above_the_balance_is_rejected()
    {
        Deposit(3m);

        Result<WalletTransaction> result = _wallet.PlaceBet(Guid.NewGuid(), Money.From(4m));

        Assert.Equal(WalletError.InsufficientFunds, result.Error);
        Assert.Equal(Money.From(3m), _wallet.Balance);
    }

    [Fact]
    public void A_repeated_bet_is_charged_once()
    {
        Deposit(10m);
        var roundId = Guid.NewGuid();
        Result<WalletTransaction> first = _wallet.PlaceBet(roundId, Money.From(4m));

        Result<WalletTransaction> second = _wallet.PlaceBet(roundId, Money.From(4m));

        Assert.Same(first.Value, second.Value);
        Assert.Equal(Money.From(6m), _wallet.Balance);
    }

    [Theory]
    [InlineData(7, 13)]
    [InlineData(0, 6)]
    public void SettleBet_adds_the_win_and_records_it(int win, int expectedBalance)
    {
        Guid roundId = Bet(deposit: 10m, bet: 4m);

        Result<WalletTransaction> result = _wallet.SettleBet(roundId, Money.From(win));

        Assert.Equal(TransactionType.Settlement, result.Value.Type);
        Assert.Equal(Money.From(win), result.Value.Amount);
        Assert.Equal(Money.From(expectedBalance), _wallet.Balance);
    }

    [Fact]
    public void RefundBet_returns_the_bet()
    {
        Guid roundId = Bet(deposit: 10m, bet: 4m);

        Result<WalletTransaction> result = _wallet.RefundBet(roundId);

        Assert.Equal(TransactionType.Refund, result.Value.Type);
        Assert.Equal(Money.From(4m), result.Value.Amount);
        Assert.Equal(Money.From(10m), _wallet.Balance);
    }

    [Fact]
    public void A_round_without_a_bet_cannot_be_closed()
    {
        var depositId = Guid.NewGuid();
        _ = _wallet.Deposit(depositId, Money.From(10m));

        Assert.Equal(WalletError.RoundNotFound, _wallet.SettleBet(Guid.NewGuid(), Money.From(5m)).Error);
        Assert.Equal(WalletError.RoundNotFound, _wallet.RefundBet(depositId).Error);
        Assert.Equal(Money.From(10m), _wallet.Balance);
    }

    [Fact]
    public void A_second_settlement_returns_the_first_one()
    {
        Guid roundId = Bet(deposit: 10m, bet: 4m);
        Result<WalletTransaction> first = _wallet.SettleBet(roundId, Money.Zero);

        Result<WalletTransaction> second = _wallet.SettleBet(roundId, Money.From(40m));

        Assert.Same(first.Value, second.Value);
        Assert.Equal(Money.From(6m), _wallet.Balance);
    }

    [Fact]
    public void A_settled_round_cannot_be_refunded()
    {
        Guid roundId = Bet(deposit: 10m, bet: 4m);
        Result<WalletTransaction> settlement = _wallet.SettleBet(roundId, Money.Zero);

        Result<WalletTransaction> refund = _wallet.RefundBet(roundId);

        Assert.Same(settlement.Value, refund.Value);
        Assert.Equal(Money.From(6m), _wallet.Balance);
    }

    [Fact]
    public void A_refunded_round_cannot_win()
    {
        Guid roundId = Bet(deposit: 10m, bet: 4m);
        Result<WalletTransaction> refund = _wallet.RefundBet(roundId);

        Result<WalletTransaction> settlement = _wallet.SettleBet(roundId, Money.From(40m));

        Assert.Same(refund.Value, settlement.Value);
        Assert.Equal(Money.From(10m), _wallet.Balance);
    }

    [Fact]
    public void A_win_above_the_maximum_leaves_the_round_open()
    {
        _ = _wallet.Deposit(Guid.NewGuid(), Money.MaxValue);
        var roundId = Guid.NewGuid();
        _ = _wallet.PlaceBet(roundId, Money.From(1m));

        _ = Assert.Throws<OverflowException>(() => _wallet.SettleBet(roundId, Money.From(2m)));

        Assert.True(_wallet.RefundBet(roundId).IsSuccess);
        Assert.Equal(Money.MaxValue, _wallet.Balance);
    }

    [Fact]
    public void Parallel_settlements_of_one_round_pay_once()
    {
        Guid roundId = Bet(deposit: 10m, bet: 4m);

        _ = Parallel.For(0, 1_000, _ => _wallet.SettleBet(roundId, Money.From(7m)));

        Assert.Equal(Money.From(13m), _wallet.Balance);
        Assert.Equal(3, _wallet.Transactions.Count);
    }

    [Fact]
    public void The_history_explains_the_balance()
    {
        Guid settled = Bet(deposit: 20m, bet: 5m);
        _ = _wallet.SettleBet(settled, Money.From(8m));
        var refunded = Guid.NewGuid();
        _ = _wallet.PlaceBet(refunded, Money.From(2m));
        _ = _wallet.RefundBet(refunded);
        _ = _wallet.Withdraw(Guid.NewGuid(), Money.From(3m));

        Money balance = Money.Zero;
        foreach (WalletTransaction transaction in _wallet.Transactions)
        {
            bool isDebit = transaction.Type is TransactionType.Withdrawal or TransactionType.Bet;
            balance = isDebit ? balance - transaction.Amount : balance + transaction.Amount;

            Assert.Equal(balance, transaction.BalanceAfter);
        }

        Assert.Equal(_wallet.Balance, balance);
    }

    private Guid Bet(decimal deposit, decimal bet)
    {
        Deposit(deposit);
        var roundId = Guid.NewGuid();
        _ = _wallet.PlaceBet(roundId, Money.From(bet));
        return roundId;
    }

    private void Deposit(decimal amount)
    {
        _ = _wallet.Deposit(Guid.NewGuid(), Money.From(amount));
    }
}
