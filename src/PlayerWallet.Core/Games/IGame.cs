using PlayerWallet.Core.Wallets;

namespace PlayerWallet.Core.Games;

/// <summary>A game decides the win of a bet. It never touches the wallet.</summary>
public interface IGame
{
    /// <summary>Returns the win amount. Zero means that the bet lost.</summary>
    Money Play(Money bet);
}
