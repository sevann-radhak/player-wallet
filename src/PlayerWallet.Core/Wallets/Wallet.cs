namespace PlayerWallet.Core.Wallets;

/// <summary>
/// The balance of one player. The same operation sent twice has one effect.
/// Safe for concurrent use inside one process, not across processes.
/// </summary>
public sealed class Wallet(TimeProvider timeProvider)
{
    private readonly Lock _lock = new();
    private readonly List<WalletTransaction> _transactions = [];
    private readonly Dictionary<Guid, WalletTransaction> _operations = [];
    private readonly Dictionary<Guid, WalletTransaction> _closedRounds = [];
    private Money _balance = Money.Zero;

    public Money Balance
    {
        get
        {
            // A decimal is not read atomically.
            lock (_lock)
            {
                return _balance;
            }
        }
    }

    /// <summary>A copy of the history, oldest first.</summary>
    public IReadOnlyList<WalletTransaction> Transactions
    {
        get
        {
            lock (_lock)
            {
                return _transactions.ToArray();
            }
        }
    }

    public Result<WalletTransaction> Deposit(Guid operationId, Money amount)
    {
        return Apply(operationId, TransactionType.Deposit, amount);
    }

    public Result<WalletTransaction> Withdraw(Guid operationId, Money amount)
    {
        return Apply(operationId, TransactionType.Withdrawal, amount);
    }

    /// <summary>Takes the money of a bet before the outcome is known.</summary>
    public Result<WalletTransaction> PlaceBet(Guid roundId, Money amount)
    {
        return Apply(roundId, TransactionType.Bet, amount);
    }

    /// <summary>Closes a round with its win. A win of zero means that the bet lost.</summary>
    public Result<WalletTransaction> SettleBet(Guid roundId, Money winAmount)
    {
        return CloseRound(roundId, TransactionType.Settlement, winAmount);
    }

    /// <summary>Closes a round that failed and returns the bet.</summary>
    public Result<WalletTransaction> RefundBet(Guid roundId)
    {
        return CloseRound(roundId, TransactionType.Refund, winAmount: null);
    }

    private Result<WalletTransaction> Apply(Guid operationId, TransactionType type, Money amount)
    {
        if (amount == Money.Zero)
        {
            return Result<WalletTransaction>.Failure(WalletError.InvalidAmount);
        }

        // The funds check and the change of the balance are one step.
        lock (_lock)
        {
            // Before the funds check: a repeat must succeed even if the first one left no funds.
            if (_operations.TryGetValue(operationId, out WalletTransaction? previous))
            {
                return previous.Type == type && previous.Amount == amount
                    ? Result<WalletTransaction>.Success(previous)
                    : Result<WalletTransaction>.Failure(WalletError.OperationConflict);
            }

            bool isDebit = type is TransactionType.Withdrawal or TransactionType.Bet;

            if (isDebit && amount > _balance)
            {
                return Result<WalletTransaction>.Failure(WalletError.InsufficientFunds);
            }

            Money balanceAfter = isDebit ? _balance - amount : _balance + amount;
            WalletTransaction transaction = Record(operationId, type, amount, balanceAfter);

            // Only accepted operations are stored, so a rejected one can be sent again.
            _operations.Add(operationId, transaction);

            return Result<WalletTransaction>.Success(transaction);
        }
    }

    /// <summary>The settlement or refund of a round, or null if the round is open or unknown.</summary>
    public WalletTransaction? FindClose(Guid roundId)
    {
        lock (_lock)
        {
            return _closedRounds.GetValueOrDefault(roundId);
        }
    }

    private Result<WalletTransaction> CloseRound(Guid roundId, TransactionType type, Money? winAmount)
    {
        lock (_lock)
        {
            // The first close wins: a repeated round cannot get a second result.
            if (_closedRounds.TryGetValue(roundId, out WalletTransaction? closed))
            {
                return Result<WalletTransaction>.Success(closed);
            }

            if (!_operations.TryGetValue(roundId, out WalletTransaction? bet) || bet.Type != TransactionType.Bet)
            {
                return Result<WalletTransaction>.Failure(WalletError.RoundNotFound);
            }

            // A refund has no win: it returns the amount of the bet.
            Money amount = winAmount ?? bet.Amount;
            WalletTransaction transaction = Record(roundId, type, amount, _balance + amount);
            _closedRounds.Add(roundId, transaction);

            return Result<WalletTransaction>.Success(transaction);
        }
    }

    // The caller holds the lock.
    private WalletTransaction Record(Guid operationId, TransactionType type, Money amount, Money balanceAfter)
    {
        var transaction = new WalletTransaction(
            operationId, type, amount, balanceAfter, timeProvider.GetUtcNow());

        _transactions.Add(transaction);
        _balance = balanceAfter;

        return transaction;
    }
}
