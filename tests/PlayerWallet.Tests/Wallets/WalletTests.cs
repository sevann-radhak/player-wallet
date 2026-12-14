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

    private void Deposit(decimal amount)
    {
        _ = _wallet.Deposit(Guid.NewGuid(), Money.From(amount));
    }
}
