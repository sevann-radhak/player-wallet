using System.Globalization;
using PlayerWallet.Core.Wallets;

namespace PlayerWallet.Tests.Wallets;

public class MoneyTests
{
    [Theory]
    [InlineData("-0.01")]
    [InlineData("10.555")]
    [InlineData("1.000")]
    [InlineData("0.99999999999999999999999999999")]
    [InlineData("792281625142643375935439503.36")]
    public void TryFrom_rejects_an_invalid_amount(string value)
    {
        Assert.False(Money.TryFrom(Parse(value), out _));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => Money.From(Parse(value)));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.01")]
    [InlineData("10.50")]
    [InlineData("792281625142643375935439503.35")]
    public void TryFrom_accepts_a_valid_amount(string value)
    {
        Assert.True(Money.TryFrom(Parse(value), out Money money));
        Assert.Equal(Parse(value), money.Value);
    }

    [Fact]
    public void Amounts_with_different_scale_are_equal()
    {
        Assert.Equal(Money.From(10m), Money.From(10.00m));
    }

    [Fact]
    public void Adds_subtracts_and_compares()
    {
        var ten = Money.From(10m);
        var three = Money.From(3.50m);

        Assert.Equal(Money.From(13.50m), ten + three);
        Assert.Equal(Money.From(6.50m), ten - three);
        Assert.True(three < ten);
    }

    [Fact]
    public void Addition_above_the_maximum_throws()
    {
        _ = Assert.Throws<OverflowException>(() => Money.MaxValue + Money.From(0.01m));
    }

    [Fact]
    public void Subtraction_below_zero_throws()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => Money.From(1m) - Money.From(1.01m));
    }

    [Theory]
    [InlineData("5", 707, "35.35")]
    [InlineData("1.25", 50, "0.62")]   // 0.625: the half goes to the even cent, down
    [InlineData("1.35", 50, "0.68")]   // 0.675: the half goes to the even cent, up
    [InlineData("10", 0, "0")]
    public void Multiplies_by_hundredths_and_rounds_to_even(string amount, int hundredths, string expected)
    {
        Money product = Money.From(Parse(amount)).MultiplyByHundredths(hundredths);

        Assert.Equal(Money.From(Parse(expected)), product);
    }

    private static decimal Parse(string value)
    {
        return decimal.Parse(value, CultureInfo.InvariantCulture);
    }
}
