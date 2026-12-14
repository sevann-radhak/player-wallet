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

            var isDebit = type == TransactionType.Withdrawal;

            if (isDebit && amount > _balance)
            {
                return Result<WalletTransaction>.Failure(WalletError.InsufficientFunds);
            }

            Money balanceAfter = isDebit ? _balance - amount : _balance + amount;
            var transaction = new WalletTransaction(
                operationId, type, amount, balanceAfter, timeProvider.GetUtcNow());

            // Only accepted operations are stored, so a rejected one can be sent again.
            _operations.Add(operationId, transaction);
            _transactions.Add(transaction);
            _balance = balanceAfter;

            return Result<WalletTransaction>.Success(transaction);
        }
    }
}
