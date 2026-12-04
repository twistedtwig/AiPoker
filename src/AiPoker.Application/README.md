# AiPoker.Application

Use cases, written as **one command or one query per action** on hoh-Architecture CQRS.

## How a request flows

1. The host builds a command or query. For player actions it includes an `ActorContext` (account, persona, actor type) taken from the token.
2. `ICommandDispatcher` validates it with its AutoValidator profile, if one is registered, then runs it through hoh's `IQueryCommandExecutor`. The executor logs it to the command-log database.
3. The handler loads what it needs, applies the change (asking the game engine where relevant), saves, and only then sends notifications through `ITableNotifier`.
4. Failures come back as a `FailureMessage` with a kind (`Invalid`, `NotFound`, `Forbidden`, `Conflict`) and the standard `ValidationResult`.

## Commands and queries

| Area | Commands | Queries |
|---|---|---|
| Accounts | `RegisterAccount`, `ChangePassword`, `CreateAiPersona`, `RotateAiPersonaSecret`, `DeactivateAiPersona`, `RevokeAccountTokens`, `RevokePersonaTokens` | `GetAccount`, `GetPersona` |
| Tables | `EnsureTable`, `JoinTable`, `TakeSeat`, `BuyIn`, `SitIn`, `SitOut`, `StandUp`, `LeaveTable` | `FindGameTypes`, `FindOpenTables`, `GetTableDetail`, `IsTableMember`, `FindRankings`, `FindDueTableWork` |
| Hands | `StartNextHand` (system), `MakePlayerAction`, `ApplyTimeout` (system) | |

`TableWorkflow` holds the steps several table commands share:

- loading a table;
- applying an engine step to the database;
- finishing a hand: results, cash-outs, scheduling the next hand;
- queueing notifications until after the save.

Each command still makes its own decisions. Table changes are serialised per table (`ITableLockProvider`) and protected by the table's concurrency token.

## Interfaces implemented elsewhere

| Interface | Implemented in |
|---|---|
| `IAppDbContext` | Infrastructure (EF Core) |
| `IIdentityService` | Infrastructure (ASP.NET Identity) |
| `IAiClientRegistry` | Infrastructure (OpenIddict) |
| `ITokenRevocationService` | Infrastructure (OpenIddict) |
| `ITableNotifier` | API (SignalR) |

Register everything with `services.AddAiPokerApplication()`.
