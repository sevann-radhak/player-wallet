using System.Security.Cryptography;

namespace PlayerWallet.Core.Games;

/// <summary>Cryptographic source: no seed to guess and no modulo bias.</summary>
public sealed class CryptoRandomSource : IRandomSource
{
    public int Next(int minInclusive, int maxExclusive)
    {
        return RandomNumberGenerator.GetInt32(minInclusive, maxExclusive);
    }
}
