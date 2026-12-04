# AiPoker.Games.Abstractions

The contract between the server and any game. It has no dependencies.

- `ICardGameEngine`: a **pure, JSON-in / JSON-out** engine.
  - `StartHand(request)` returns state JSON plus events.
  - `ApplyAction(state, action)` and `ApplyTimeout(state)` return new state JSON plus events, or a rejection that leaves the state unchanged.
  - `GetSnapshot(state)` gives what the host needs: whose turn it is, stacks, and whether the hand is complete.
  - `GetView(state, seat)` gives what a viewer may see.
  - `ValidateSettings` and `GetSettingsSummary` handle the engine-owned table settings, such as blinds.
- `GameEvent` + `EventAudience`: every event says who may see it. `Everyone` means everyone at the table; `Seat(n)` means only the persona in seat n. Engines decide visibility; the host only delivers.
- `PlayerAction`, `ActionOptions`, `AvailableAction`: what a player may do and what they chose. Bet and raise amounts are "to" totals.
- `GameTypeDefinition`, `GameEngineRegistry`: game types are identified by fixed Guids. The registry finds the engine for a table's game type.

Because state is plain JSON stored after every command, engines keep nothing in memory and hands survive restarts.
