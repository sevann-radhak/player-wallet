using System.Globalization;
using PlayerWallet.Core.Wallets;

namespace PlayerWallet.ConsoleApp;

public static class CommandParser
{
    // Not NumberStyles.Number: it accepts group separators, so "10,50" would be 1050.
    private const NumberStyles _amountStyle = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign;

    public static PlayerCommand Parse(string line)
    {
        // Some shells put a byte order mark before piped text.
        string[] words = line.TrimStart('\uFEFF').Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        return words.Length == 0
            ? new PlayerCommand(CommandKind.Unknown)
            : words[0].ToLowerInvariant() switch
            {
                "deposit" => WithAmount(CommandKind.Deposit, words),
                "withdraw" => WithAmount(CommandKind.Withdraw, words),
                "bet" => WithAmount(CommandKind.Bet, words),
                "exit" when words.Length == 1 => new PlayerCommand(CommandKind.Exit),
                _ => new PlayerCommand(CommandKind.Unknown)
            };
    }

    private static PlayerCommand WithAmount(CommandKind kind, string[] words)
    {
        return words.Length == 2
            && decimal.TryParse(words[1], _amountStyle, CultureInfo.InvariantCulture, out decimal value)
            && Money.TryFrom(value, out Money amount)
            && amount > Money.Zero
            ? new PlayerCommand(kind, amount)
            : new PlayerCommand(CommandKind.InvalidAmount);
    }
}
