# Player Wallet

A .NET console application that simulates a player wallet with a simple slot game.
The player deposits, withdraws and bets. The balance starts at $0.

## Run and test

You need the .NET 10 SDK or later, with the .NET 10 runtime.
Run these commands from the root of the repository.

```
dotnet run --project src/PlayerWallet.ConsoleApp
dotnet test
```

## Commands

| Command | Effect |
|---|---|
| `deposit <amount>` | Adds money to the wallet. |
| `withdraw <amount>` | Takes money from the wallet. |
| `bet <amount>` | Plays one round of the game. |
| `exit` | Ends the game. |

Amounts are positive numbers with at most two decimals. The decimal separator is a point.
Commands are not case sensitive.

A short session (the wins are random):

```
Please, submit action:
deposit 20
Your deposit of $20 was successful. Your current balance is: $20

Please, submit action:
bet 5
Congrats - you won $7.35! Your current balance is: $22.35

Please, submit action:
bet 5
No luck this time! Your current balance is: $17.35

Please, submit action:
exit
Thank you for playing! Hope to see you again soon.

Press any key to exit.
```

## Configuration

The rules of the game are in [`appsettings.json`](src/PlayerWallet.ConsoleApp/appsettings.json).
You can change them without a new build of the code.
The file must be next to the program. The app stops if the file is missing.

| Setting | Default |
|---|---|
| Bet limits (`MinBet`, `MaxBet`) | $1 to $10, both included |

| Outcome | Weight | Win, as a multiple of the bet |
|---|---|---|
| `Loss` | 50 | x0 |
| `SmallWin` | 40 | more than x0, up to x2 |
| `BigWin` | 10 | more than x2, up to x10 |

You can also override a value on the command line:

```
dotnet run --project src/PlayerWallet.ConsoleApp -- --Game:MaxBet=20
```

The application does not start with invalid rules. It shows the reason and returns exit code 1.

## Structure

```
src/PlayerWallet.Core          Domain logic. No NuGet packages, no console, no configuration.
  Wallets/                     Money, Wallet, transaction history
  Games/                       Slot game, rules, random source
  Betting/                     One betting round
src/PlayerWallet.ConsoleApp    Configuration, command parsing, player text, composition
tests/PlayerWallet.Tests       Unit tests and a full session test
```

`ConsoleApp` depends on `Core`. `Core` depends on nothing.
There is no infrastructure layer yet, because there is nothing to put in it.

## Design decisions

**Money is a `decimal` inside a `Money` value object.**
The rules (never negative, at most two decimals) live in one place. Wins are rounded to the cent
with `ToEven`, which favors no side. The cost is one more type to learn.

**The bet is taken before the outcome is known.**
A round is two wallet operations: place the bet, then settle it. If the game or the settlement
fails, the bet is refunded. A round closes only once. The cost is one more state: a bet that is
placed and not settled.

```mermaid
sequenceDiagram
    participant C as Console
    participant B as BettingService
    participant W as Wallet
    participant G as SlotGame
    C->>B: PlayRound(roundId, bet)
    B->>B: Check the bet limits
    B->>W: PlaceBet(roundId, bet)
    Note over W: The bet is taken first
    B->>G: Play(bet)
    alt The round completes
        G-->>B: Win, zero if the bet lost
        B->>W: SettleBet(roundId, win)
        B-->>C: Win and new balance
    else The game or the settlement fails
        B->>W: RefundBet(roundId)
        B--xC: The same exception
    end
```

**Operations are idempotent.**
Each operation has an id. The same id with the same data returns the first result and changes
nothing. The console never retries, but a wallet API needs this. The cost is an index that grows
with the history.

**One lock protects the wallet.**
The funds check and the balance change are one step, so two operations cannot spend the same money.
The lock protects one process only. Several instances need that protection in the database.

**Chance is a dependency.**
The application uses a cryptographic random source. Tests use a scripted or a seeded one, so they
give the same result on each run. The cost is one interface.

**Expected rejections are results, failures are exceptions.**
Insufficient funds or a bet out of limits are normal cases and return a result. A bug throws.
If a round fails, the game loop logs it to stderr, refunds the bet, tells the player and continues.

## Assumptions

- "Up to x2" means more than x0 and up to x2. "Between x2 and x10" means more than x2 and up to x10.
  Inside a band, every multiplier in steps of 0.01 has the same probability.
- A win can be equal to or less than the bet. The message shows the win, not the net result, so
  the player can read "Congrats - you won $3!" after a bet of $10.
- The 50/40/10 split is a probability for each bet. It is not an exact count in every 100 bets.
- A bet can have cents. More than two decimals are rejected. Only an amount with more than 28 digits is rounded, because of the limit of the `decimal` type.
- A withdrawal or a bet above the balance is rejected.
- There is one currency and no limit for deposits, other than the range of the type.
- The end of the input is the same as `exit`.

## Return to player

With these rules the game returns about 100% of the money bet over time (100.25% in theory).
A commercial game needs a house edge, so a real deployment would use another table.
The table is configuration.

## Not included

| Topic | How it would grow |
|---|---|
| Persistence | A wallet row and a transactions table, updated in one database transaction. Two unique indexes: one on the operation id for deposits, withdrawals and bets, and one on the round id for its close (settlement or refund). |
| Crash recovery | At start, find bets without a close, then settle or refund them. |
| Several instances | A stateless API. The database resolves concurrent changes for one player. |
| Events for bonuses | An outbox table, then publish to a message broker. |
| Player identity, limits, game certification | Outside the scope of this exercise. |
