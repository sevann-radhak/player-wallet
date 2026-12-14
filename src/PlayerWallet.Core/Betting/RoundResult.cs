using PlayerWallet.Core.Wallets;

namespace PlayerWallet.Core.Betting;

public enum RoundStatus
{
    Completed,
    Refunded,
    BetOutOfLimits,
    Rejected
}

/// <summary>
/// What the player gets back from one round. The error is present only when the wallet rejected the bet.
/// </summary>
public sealed record RoundResult(RoundStatus Status, Money Win, Money Balance, WalletError? Error = null);
