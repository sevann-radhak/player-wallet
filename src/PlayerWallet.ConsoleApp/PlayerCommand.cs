using PlayerWallet.Core.Wallets;

namespace PlayerWallet.ConsoleApp;

public enum CommandKind
{
    Deposit,
    Withdraw,
    Bet,
    Exit,
    Unknown,
    InvalidAmount
}

/// <summary>What the player typed. The amount is present only for deposit, withdraw and bet.</summary>
public sealed record PlayerCommand(CommandKind Kind, Money Amount = default);
