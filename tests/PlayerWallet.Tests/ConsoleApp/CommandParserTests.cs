using System.Globalization;
using PlayerWallet.ConsoleApp;
using PlayerWallet.Core.Wallets;

namespace PlayerWallet.Tests.ConsoleApp;

public class CommandParserTests
{
    [Theory]
    [InlineData("deposit 10", CommandKind.Deposit, "10")]
    [InlineData("withdraw 44.00", CommandKind.Withdraw, "44.00")]
    [InlineData("bet 1.50", CommandKind.Bet, "1.50")]
    [InlineData("  BeT    5  ", CommandKind.Bet, "5")]
    [InlineData("deposit +5", CommandKind.Deposit, "5")]
    public void Reads_a_command_with_an_amount(string line, CommandKind kind, string amount)
    {
        PlayerCommand command = CommandParser.Parse(line);

        decimal expected = decimal.Parse(amount, CultureInfo.InvariantCulture);
        Assert.Equal(new PlayerCommand(kind, Money.From(expected)), command);
    }

    [Fact]
    public void Ignores_a_byte_order_mark_from_a_pipe()
    {
        Assert.Equal(new PlayerCommand(CommandKind.Exit), CommandParser.Parse("\uFEFFexit"));
    }

    [Theory]
    [InlineData("exit")]
    [InlineData(" EXIT ")]
    public void Reads_exit(string line)
    {
        Assert.Equal(new PlayerCommand(CommandKind.Exit), CommandParser.Parse(line));
    }

    [Theory]
    [InlineData("deposit")]
    [InlineData("deposit 0")]
    [InlineData("deposit -5")]
    [InlineData("deposit 10,50")]
    [InlineData("deposit 1,000")]
    [InlineData("deposit 10.555")]
    [InlineData("deposit ten")]
    [InlineData("deposit $10")]
    [InlineData("deposit 1e3")]
    [InlineData("deposit 10 20")]
    [InlineData("bet 999999999999999999999999999999")]
    public void Rejects_an_invalid_amount(string line)
    {
        Assert.Equal(new PlayerCommand(CommandKind.InvalidAmount), CommandParser.Parse(line));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("balance")]
    [InlineData("deposit10")]
    [InlineData("exit now")]
    public void Rejects_an_unknown_command(string line)
    {
        Assert.Equal(new PlayerCommand(CommandKind.Unknown), CommandParser.Parse(line));
    }

    [Fact]
    public void The_decimal_separator_is_a_point_in_every_culture()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("es-AR");

            Assert.Equal(Money.From(10.50m), CommandParser.Parse("deposit 10.50").Amount);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
