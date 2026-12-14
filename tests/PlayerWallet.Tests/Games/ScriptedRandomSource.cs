using PlayerWallet.Core.Games;

namespace PlayerWallet.Tests.Games;

/// <summary>Returns the given numbers in order, so a test has no luck.</summary>
internal sealed class ScriptedRandomSource(params int[] draws) : IRandomSource
{
    private readonly Queue<int> _draws = new(draws);

    public int Remaining => _draws.Count;

    public int Next(int minInclusive, int maxExclusive)
    {
        int draw = _draws.Dequeue();
        Assert.InRange(draw, minInclusive, maxExclusive - 1);

        return draw;
    }
}
