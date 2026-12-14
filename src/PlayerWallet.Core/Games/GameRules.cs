using PlayerWallet.Core.Wallets;

namespace PlayerWallet.Core.Games;

/// <summary>Bet limits and outcome table. Invalid rules cannot be created.</summary>
public sealed class GameRules
{
    public GameRules(Money minBet, Money maxBet, IEnumerable<OutcomeBand> bands)
    {
        ArgumentNullException.ThrowIfNull(bands);

        if (minBet == Money.Zero)
        {
            throw new ArgumentException("The minimum bet must be above zero.", nameof(minBet));
        }

        if (minBet > maxBet)
        {
            throw new ArgumentException("The minimum bet is above the maximum bet.", nameof(minBet));
        }

        OutcomeBand[] copy = [.. bands];

        if (copy.Length == 0)
        {
            throw new ArgumentException("At least one outcome is necessary.", nameof(bands));
        }

        // A long sum, so that large weights fail here with a clear message.
        long totalWeight = copy.Sum(band => (long)band.Weight);

        if (totalWeight > int.MaxValue)
        {
            throw new ArgumentException("The sum of the weights is too large.", nameof(bands));
        }

        MinBet = minBet;
        MaxBet = maxBet;
        Bands = Array.AsReadOnly(copy);
        TotalWeight = (int)totalWeight;
    }

    public Money MinBet { get; }

    public Money MaxBet { get; }

    public IReadOnlyList<OutcomeBand> Bands { get; }

    public int TotalWeight { get; }
}
