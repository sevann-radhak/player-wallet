using System.Globalization;
using PlayerWallet.Core.Wallets;

namespace PlayerWallet.ConsoleApp;

/// <summary>All the text that the player reads, and the money format.</summary>
public static class Messages
{
    public const string Prompt = "Please, submit action:";
    public const string Farewell = "Thank you for playing! Hope to see you again soon.";
    public const string PressAnyKey = "Press any key to exit.";

    public const string InvalidAmount =
        "Invalid amount. Enter a positive number with at most two decimals, for example 10 or 10.50.";

    public const string UnknownCommand =
        "Unknown command. Use: deposit <amount>, withdraw <amount>, bet <amount> or exit.";

    public static string Deposited(Money amount, Money balance)
    {
        return $"Your deposit of {Format(amount)} was successful. {CurrentBalance(balance)}";
    }

    public static string Withdrawn(Money amount, Money balance)
    {
        return $"Your withdrawal of {Format(amount)} was successful. {CurrentBalance(balance)}";
    }

    public static string Won(Money win, Money balance)
    {
        return $"Congrats - you won {Format(win)}! {CurrentBalance(balance)}";
    }

    public static string Lost(Money balance)
    {
        return $"No luck this time! {CurrentBalance(balance)}";
    }

    public static string InsufficientFunds(Money balance)
    {
        return $"Insufficient funds. {CurrentBalance(balance)}";
    }

    public static string DepositTooLarge(Money balance)
    {
        return $"The deposit is too large. {CurrentBalance(balance)}";
    }

    public static string BetOutOfLimits(Money minBet, Money maxBet, Money balance)
    {
        return $"Bets must be between {Format(minBet)} and {Format(maxBet)}. {CurrentBalance(balance)}";
    }

    public static string RoundCancelled(Money balance)
    {
        return $"The round was cancelled and your bet was returned. {CurrentBalance(balance)}";
    }

    /// <summary>An amount typed without decimals stays without them: $10, but $44.00.</summary>
    public static string Format(Money money)
    {
        string format = money.Value.Scale == 0 ? "0" : "0.00";

        return "$" + money.Value.ToString(format, CultureInfo.InvariantCulture);
    }

    private static string CurrentBalance(Money balance)
    {
        return $"Your current balance is: {Format(balance)}";
    }
}
