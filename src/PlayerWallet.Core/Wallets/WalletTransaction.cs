namespace PlayerWallet.Core.Wallets;

/// <summary>The record of one balance change. The amount is never negative: the type gives the direction.</summary>
public sealed record WalletTransaction(
    Guid OperationId,
    TransactionType Type,
    Money Amount,
    Money BalanceAfter,
    DateTimeOffset OccurredAt);
