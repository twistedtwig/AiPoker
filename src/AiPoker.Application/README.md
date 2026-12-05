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
| Tables | `EnsureArea` (system), `EnsureTable`, `JoinTable`, `TakeSeat`, `BuyIn`, `SitIn`, `SitOut`, `StandUp`, `LeaveTable` | `FindGameTypes`, `FindAreas`, `FindOpenTables`, `GetTableDetail`, `IsTableMember`, `FindDueTableWork` |
| Hands | `StartNextHand` (system), `MakePlayerAction`, `ApplyTimeout` (system) | |
| Statistics and XP (system, run by jobs) | `CalculateHandStatistics`, `RollUpPersonaStatistics`, `RebuildPersonaStatistics`, `ProcessTableSession`, `RecalculateCurrentXp` | `FindRankings`, `GetPersonaProfile` |
| Jobs | `EnsureRecurringJob` (system), `PurgeCompletedJobs` (system), `RetryBackgroundJob`, `CancelBackgroundJob` (admin) | `FindBackgroundJobs`, `GetBackgroundJobOverview` (admin) |
| Admin | `DisableAccount`, `EnableAccount` | `FindAccounts`, `GetAccountAdminDetail` |

## Folders

Each use case has its own folder and namespace holding the command or query, its handler, its AutoValidator profile and any result or job-handler type that belongs to it, one type per file. For example `Tables/TakeSeat/` holds `TakeSeatCommand`, `TakeSeatCommandProfile` and `TakeSeatCommandHandler` in `AiPoker.Application.Tables.TakeSeat`. Shared code for an area (such as `TableWorkflow`) sits in the area folder.

| Folder | Contents |
|---|---|
| `Common/` | Dispatcher, actor, results, the system-admin command policy, password rules |
| `Tables/` | Table and hand commands, `TableWorkflow`, table requirements, areas |
| `Jobs/` | `IBackgroundJobScheduler` (immediate, delayed, debounced), `BackgroundJobRunner`, job admin commands |
| `Statistics/` | Hand outcome totals and period roll-ups, `PeriodRollUp<T>`, `IGameStatisticsModule` and the Hold'em module, job handlers |
| `Progression/` | `XpRules`, `LevelCalculator`, `XpService`, badges, rankings, profiles |
| `Admin/` | Account administration |

**System administrators.** `CommandDispatcher` refuses any command whose `ActorContext` is a system administrator unless the command implements `ISystemAdminCommand` or `IOwnAccountCommand`.

**Statistics never drift.** Statistics rows hold only additive counters, so periods are built from smaller periods exactly (weeks and months from days, years from months, all-time from years). Percentages are calculated when read.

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
