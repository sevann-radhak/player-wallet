namespace PlayerWallet.Core.Games;

/// <summary>Chance as a dependency, so that tests can control it.</summary>
public interface IRandomSource
{
    /// <summary>A number from the minimum up to, but not including, the maximum.</summary>
    int Next(int minInclusive, int maxExclusive);
}
