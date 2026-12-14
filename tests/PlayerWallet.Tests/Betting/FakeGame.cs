using PlayerWallet.Core.Games;
using PlayerWallet.Core.Wallets;

namespace PlayerWallet.Tests.Betting;

/// <summary>A game that wins, loses or fails when the test says so.</summary>
internal sealed class FakeGame : IGame
{
    public Money Win { get; set; } = Money.Zero;

    public Exception? Failure { get; set; }

    public int Plays { get; private set; }

    public Money Play(Money bet)
    {
        Plays++;

        return Failure is null ? Win : throw Failure;
    }
}
