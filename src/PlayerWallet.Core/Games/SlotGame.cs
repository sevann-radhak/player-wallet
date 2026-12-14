using PlayerWallet.Core.Wallets;

namespace PlayerWallet.Core.Games;

/// <summary>
/// Two draws per round: the outcome band by weight, then the multiplier inside the band.
/// The bet amount never changes the probabilities.
/// </summary>
public sealed class SlotGame(GameRules rules, IRandomSource random) : IGame
{
    public Money Play(Money bet)
    {
        OutcomeBand band = DrawBand();

        return bet.MultiplyByHundredths(DrawMultiplier(band));
    }

    private OutcomeBand DrawBand()
    {
        int ticket = random.Next(0, rules.TotalWeight);

        foreach (OutcomeBand band in rules.Bands)
        {
            if (ticket < band.Weight)
            {
                return band;
            }

            ticket -= band.Weight;
        }

        throw new InvalidOperationException("The random source returned a number out of range.");
    }

    private int DrawMultiplier(OutcomeBand band)
    {
        // A fixed multiplier needs no draw. Otherwise the minimum is excluded and the maximum included.
        return band.MinHundredths == band.MaxHundredths
            ? band.MinHundredths
            : random.Next(band.MinHundredths + 1, band.MaxHundredths + 1);
    }
}
