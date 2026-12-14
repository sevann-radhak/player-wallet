namespace PlayerWallet.Core.Games;

/// <summary>
/// One possible result of a round. The multiplier goes from more than the minimum
/// up to and including the maximum. If both are equal, the multiplier is fixed.
/// </summary>
public sealed class OutcomeBand
{
    // The random draw needs "maximum + 1" to fit in an int.
    private const decimal MultiplierLimit = (int.MaxValue - 1) / 100m;

    public OutcomeBand(string name, int weight, decimal minMultiplier, decimal maxMultiplier)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(weight);

        Name = name;
        Weight = weight;
        MinHundredths = ToHundredths(minMultiplier, nameof(minMultiplier));
        MaxHundredths = ToHundredths(maxMultiplier, nameof(maxMultiplier));

        if (MinHundredths > MaxHundredths)
        {
            throw new ArgumentException($"Outcome '{name}': the minimum multiplier is above the maximum.");
        }
    }

    public string Name { get; }

    /// <summary>Probability of this band, relative to the sum of all the weights.</summary>
    public int Weight { get; }

    /// <summary>Multipliers are integers in hundredths, so 707 means x7.07.</summary>
    public int MinHundredths { get; }

    public int MaxHundredths { get; }

    private static int ToHundredths(decimal multiplier, string paramName)
    {
        bool isValid = multiplier >= 0
            && multiplier <= MultiplierLimit
            && decimal.Round(multiplier, 2) == multiplier;

        return isValid
            ? (int)(multiplier * 100)
            : throw new ArgumentOutOfRangeException(paramName, multiplier, "Not a valid multiplier.");
    }
}
