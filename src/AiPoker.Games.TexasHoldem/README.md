# AiPoker.Games.TexasHoldem

Texas Hold'em rules, with no I/O.

| Type | Role |
|---|---|
| `TexasHoldemEngine` | The rules. It mutates a `TexasHoldemHandState` and returns events |
| `TexasHoldemGameEngine` | Adapts it to `ICardGameEngine` (JSON state) |
| `TexasHoldemSettings` | Blinds, bet sizes, cap, buy-in range, action timeout, delay between hands |
| `Betting/` | `FixedLimitBettingStructure` (small/big bet, cap, half-bet rule) and `NoLimitBettingStructure` (minimum raise = last full raise) |
| `PotCalculator` | Main and side pots from each player's contribution |
| `Events/` | Everything that happens in a hand. Hole cards go privately to their owner; everything else goes to the table |
| `TexasHoldemHandView` | What a given seat (or an observer) is allowed to see |

Game types (fixed ids):

- `TexasHoldemGameTypes.FixedLimit` — default settings: blinds 1/2, bets 2/4, cap 4, buy-in 8–200.
- `TexasHoldemGameTypes.NoLimit` — default settings: blinds 1/2, buy-in 40–200.

The rules implemented are listed in the root README. Hand state includes the shuffled deck, so a hand can be reproduced. Never send state to clients; use `GetView`.
