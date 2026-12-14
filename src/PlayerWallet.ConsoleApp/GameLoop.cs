using Microsoft.Extensions.Logging;
using PlayerWallet.Core.Betting;
using PlayerWallet.Core.Games;
using PlayerWallet.Core.Wallets;

namespace PlayerWallet.ConsoleApp;

/// <summary>Reads one command at a time until the player leaves.</summary>
public sealed class GameLoop(Wallet wallet, BettingService betting, GameRules rules, ILogger<GameLoop> logger)
{
    public void Run(TextReader input, TextWriter output)
    {
        while (true)
        {
            output.WriteLine(Messages.Prompt);

            // The end of the input is the same as "exit".
            string? line = input.ReadLine();
            PlayerCommand command = line is null ? new PlayerCommand(CommandKind.Exit) : CommandParser.Parse(line);

            if (command.Kind == CommandKind.Exit)
            {
                break;
            }

            output.WriteLine(Execute(command));
            output.WriteLine();
        }

        output.WriteLine(Messages.Farewell);
        output.WriteLine();
        output.WriteLine(Messages.PressAnyKey);
    }

    // Each typed command is a new operation, so it gets a new id.
    private string Execute(PlayerCommand command)
    {
        return command.Kind switch
        {
            CommandKind.Deposit => Deposit(command.Amount),
            CommandKind.Withdraw => Withdraw(command.Amount),
            CommandKind.Bet => Bet(command.Amount),
            CommandKind.InvalidAmount => Messages.InvalidAmount,
            _ => Messages.UnknownCommand
        };
    }

    private string Deposit(Money amount)
    {
        Result<WalletTransaction> result;

        try
        {
            result = wallet.Deposit(Guid.NewGuid(), amount);
        }
        catch (OverflowException)
        {
            // The balance would be above Money.MaxValue. The wallet did not change.
            return Messages.DepositTooLarge(wallet.Balance);
        }

        return result.IsSuccess
            ? Messages.Deposited(amount, result.Value.BalanceAfter)
            : Rejection(result.Error);
    }

    private string Withdraw(Money amount)
    {
        Result<WalletTransaction> result = wallet.Withdraw(Guid.NewGuid(), amount);

        return result.IsSuccess
            ? Messages.Withdrawn(amount, result.Value.BalanceAfter)
            : Rejection(result.Error);
    }

    private string Bet(Money amount)
    {
        RoundResult result;

        try
        {
            result = betting.PlayRound(Guid.NewGuid(), amount);
        }
        catch (Exception exception)
        {
            // The bet is already refunded. The session must go on.
            logger.LogError(exception, "A round failed.");
            return Messages.RoundCancelled(wallet.Balance);
        }

        return result.Status switch
        {
            RoundStatus.Completed when result.Win > Money.Zero => Messages.Won(result.Win, result.Balance),
            RoundStatus.Completed => Messages.Lost(result.Balance),
            RoundStatus.BetOutOfLimits => Messages.BetOutOfLimits(rules.MinBet, rules.MaxBet, result.Balance),
            RoundStatus.Refunded => Messages.RoundCancelled(result.Balance),
            _ => Rejection(result.Error)
        };
    }

    private string Rejection(WalletError? error)
    {
        // Amounts are checked by the parser and ids are new, so only the funds can be a reason.
        return error == WalletError.InsufficientFunds
            ? Messages.InsufficientFunds(wallet.Balance)
            : throw new InvalidOperationException($"Unexpected wallet rejection: {error}.");
    }
}
