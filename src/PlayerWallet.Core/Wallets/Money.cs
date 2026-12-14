namespace PlayerWallet.Core.Wallets;

/// <summary>An amount of money: never negative, at most two decimals.</summary>
public readonly record struct Money : IComparable<Money>
{
    private Money(decimal value)
    {
        Value = value;
    }

    public decimal Value { get; }

    public static Money Zero => default;

    // The largest decimal that still holds cents exactly. A limit of the type, not a game rule.
    public static Money MaxValue { get; } = new(decimal.MaxValue / 100);

    public static bool TryFrom(decimal value, out Money money)
    {
        bool isValid = value >= 0 && value <= MaxValue.Value && decimal.Round(value, 2) == value;
        money = isValid ? new Money(value) : Zero;
        return isValid;
    }

    public static Money From(decimal value)
    {
        return TryFrom(value, out var money)
            ? money
            : throw new ArgumentOutOfRangeException(nameof(value), value, "Not a valid amount of money.");
    }

    public static Money operator +(Money left, Money right)
    {
        // Checked before the addition: decimal would drop cents instead of failing.
        return right.Value > MaxValue.Value - left.Value
            ? throw new OverflowException("The amount is above the maximum.")
            : new Money(left.Value + right.Value);
    }

    // A result below zero is a bug: the caller checks the funds first.
    public static Money operator -(Money left, Money right)
    {
        return From(left.Value - right.Value);
    }

    public static bool operator <(Money left, Money right)
    {
        return left.Value < right.Value;
    }

    public static bool operator >(Money left, Money right)
    {
        return left.Value > right.Value;
    }

    public static bool operator <=(Money left, Money right)
    {
        return left.Value <= right.Value;
    }

    public static bool operator >=(Money left, Money right)
    {
        return left.Value >= right.Value;
    }

    /// <summary>Multiplies by a factor in hundredths: 707 means x7.07.</summary>
    public Money MultiplyByHundredths(int hundredths)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(hundredths);

        // ToEven favours neither the player nor the house over many rounds.
        decimal product = decimal.Round(Value * (hundredths / 100m), 2, MidpointRounding.ToEven);

        return product <= MaxValue.Value
            ? new Money(product)
            : throw new OverflowException("The amount is above the maximum.");
    }

    public int CompareTo(Money other)
    {
        return Value.CompareTo(other.Value);
    }
}
