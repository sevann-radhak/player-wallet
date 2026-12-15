using PlayerWallet.Core.Games;
using PlayerWallet.Core.Wallets;

namespace PlayerWallet.Core.Betting;

/// <summary>One round: take the bet, play the game, settle the win.</summary>
public sealed class BettingService(Wallet wallet, IGame game, GameRules rules)
{
    public RoundResult PlayRound(Guid roundId, Money bet)
    {
        if (bet < rules.MinBet || bet > rules.MaxBet)
        {
            return new RoundResult(RoundStatus.BetOutOfLimits, Money.Zero, wallet.Balance);
        }

        // The money is committed before the outcome is known.
        Result<WalletTransaction> placed = wallet.PlaceBet(roundId, bet);

        if (!placed.IsSuccess)
        {
            return new RoundResult(RoundStatus.Rejected, Money.Zero, wallet.Balance, placed.Error);
        }

        // A closed round is not played again, so a repeat cannot fail in a second spin.
        WalletTransaction closing = wallet.FindClose(roundId) ?? PlayAndSettle(roundId, bet);

        // The answer comes from the stored transaction, not from the last spin:
        // a repeated round returns its first result.
        return closing.Type == TransactionType.Refund
            ? new RoundResult(RoundStatus.Refunded, Money.Zero, closing.BalanceAfter)
            : new RoundResult(RoundStatus.Completed, closing.Amount, closing.BalanceAfter);
    }

    private WalletTransaction PlayAndSettle(Guid roundId, Money bet)
    {
        try
        {
            Money win = game.Play(bet);

            return wallet.SettleBet(roundId, win).Value;
        }
        catch
        {
            // The player must not lose money because of a failure.
            _ = wallet.RefundBet(roundId);
            throw;
        }
    }
}
