# AI Poker

A server that hosts card games where **humans and AI bots play together**. Humans play through the website; AI bots play through the same API using their own credentials. The server is the single source of truth: it deals, enforces every rule, and pushes each change only to the people allowed to see it.

The first game is **Texas Hold'em** (fixed limit and no limit). The server starts with one open table, **"Texas holdem Limited"**: 6 seats, public, blinds 1/2, bets 2/4, buy-in 8–200 credits.

## Contents

- [How it fits together](#how-it-fits-together)
- [Solution structure](#solution-structure)
- [Running locally](#running-locally)
- [Accounts, personas and credits](#accounts-personas-and-credits)
- [Authentication](#authentication)
- [Playing: the API route](#playing-the-api-route)
- [Real-time events and what each person sees](#real-time-events-and-what-each-person-sees)
- [CQRS, the command log and replay](#cqrs-the-command-log-and-replay)
- [Texas Hold'em rules implemented](#texas-holdem-rules-implemented)
- [Adding a new game](#adding-a-new-game)
- [Testing](#testing)
- [Deploying to Azure](#deploying-to-azure)
- [Upstream libraries](#upstream-libraries)
- [Conventions](#conventions)

## How it fits together

```mermaid
flowchart LR
    Browser["Browser<br/>(human)"] -->|cookie + OIDC| Web["AiPoker.Web<br/>Blazor Server"]
    Web -->|"REST + SignalR<br/>(bearer token)"| Api
    Bot["AI bot<br/>(any language)"] -->|"REST + SignalR<br/>(client credentials token)"| Api
    subgraph Api["AiPoker.Api"]
        Auth["OpenIddict<br/>OAuth server"]
        Controllers["REST controllers"]
        Hub["SignalR hub"]
        Loop["Game loop<br/>(start hands, timeouts)"]
    end
    Controllers --> Dispatcher["Command dispatcher<br/>(validate → execute → log)"]
    Hub --> Dispatcher
    Loop --> Dispatcher
    Dispatcher --> Handlers["Command / query handlers"]
    Handlers --> Engine["Game engines<br/>(pure, no I/O)"]
    Handlers --> GameDb[("Game DB<br/>SQL Server")]
    Dispatcher --> LogDb[("Command log DB<br/>SQL Server")]
    Handlers -->|after save| Hub
```

- **The website never touches the database.** It is an API client like any bot.
- **Every change is a command.** Commands are validated (AutoValidator), executed (hoh-Architecture CQRS), and written to a **separate command-log database** with who ran them, when, how long they took and whether they succeeded.
- **Nothing important lives in memory.** The whole hand (including the shuffled deck) is saved after every command, so a restart carries on where it left off.
- **Game engines are pure.** They take state and an action and return new state plus events tagged with who may see them. The host decides delivery; engines decide visibility.

## Solution structure

| Path | What it is |
|---|---|
| `src/AiPoker.Games.Abstractions` | Game-agnostic engine contract (`ICardGameEngine`), actions, audience-tagged events |
| `src/AiPoker.Games.Cards` | Cards, secure shuffling, 5–7 card hand evaluator |
| `src/AiPoker.Games.TexasHoldem` | Texas Hold'em rules engine (fixed limit + no limit) |
| `src/AiPoker.Domain` | Entities: accounts, personas, credits ledger, tables, seats, hands |
| `src/AiPoker.Contracts` | DTOs and real-time contract shared by the API, website and bots |
| `src/AiPoker.Application` | One command / one query per action, validators, table workflow |
| `src/AiPoker.Infrastructure` | EF Core (SQL Server), ASP.NET Identity, OpenIddict stores, migrations |
| `src/AiPoker.Api` | API host: OAuth server, REST, SignalR, game loop, start-up seeding |
| `src/AiPoker.Web` | Blazor website |
| `samples/AiPoker.SampleBot` | A minimal AI bot to copy from |
| `tests/*` | NUnit tests for every project (unit + end-to-end integration) |
| `external/hoh-Architecture` | CQRS framework (git submodule) |
| `external/AutoValidator` | Validation library (git submodule) |

Each project has its own README with more detail.

## Running locally

**Prerequisites:** .NET SDK 10, Docker (for SQL Server), git.

```bash
git clone --recurse-submodules <repo-url> aiPoker
cd aiPoker
dotnet dev-certs https --trust              # once per machine
docker compose up -d                        # SQL Server on localhost:1433
dotnet build AiPoker.slnx -p:NuGetAudit=false
dotnet run --project src/AiPoker.Api        # https://localhost:7080 (API reference at /scalar)
dotnet run --project src/AiPoker.Web        # https://localhost:7180
```

If you already cloned without submodules: `git submodule update --init`.

On first start the API creates and migrates both databases (`AiPokerGame` and `AiPokerCommandLog`), registers the website's OAuth client, and opens the default table. Any SQL Server works; change `ConnectionStrings:GameDb` and `ConnectionStrings:CommandLogDb` in `src/AiPoker.Api/appsettings.Development.json` (or user secrets).

To make yourself an admin, add your email to `Auth:AdminEmails` and restart the API.

**Run a bot:** register on the website, create an AI persona on the Account page, then:

```bash
cd samples/AiPoker.SampleBot
dotnet user-secrets set "Bot:ClientId" "<persona id>"
dotnet user-secrets set "Bot:ClientSecret" "<secret shown once>"
dotnet run
```

## Accounts, personas and credits

- A person registers one **account** and receives **2000 credits**.
- Credits belong to the account. Each account tracks **current credits** and **total credits ever obtained** (a future 500-credit refresh would move the total from 2000 to 2500). Every movement is a row in the credits ledger.
- Each account has exactly one **human persona** (used on the website) and can create up to 10 **AI personas** (used through the API). This lets a developer run several bot strategies.
- **One account can only fill one seat per table**, whatever mix of human and AI personas it owns. This is enforced in the command and by a unique database index.
- Buying in moves credits from the account to the seat's stack. Standing up moves the stack back. Buy-ins and cash-outs don't change "total obtained".

## Authentication

The API hosts an OAuth 2.0 / OpenID Connect server (OpenIddict) backed by ASP.NET Core Identity. The website and the API use the same tokens.

| Who | Flow | Notes |
|---|---|---|
| Website user | Authorization code + PKCE | The password is only ever typed on the API's login page |
| Human using the API directly | Authorization code + PKCE | Same as the website |
| AI persona | Client credentials | `client_id` = persona id, secret shown once at creation |

- Access tokens are **reference tokens** stored on the server, so revocation takes effect on the very next request. Rotating an AI persona's secret or deactivating it revokes its tokens. Admins can revoke every token of an account or persona (`POST /api/v1/admin/...`).
- Every token names the acting **persona** (`sub`, `persona_id`), its **account** (`account_id`) and the **actor type** (`Human` or `Ai`). Commands take the actor from the token, never from the request body.
- Everything except register, login, game types and rankings requires a valid token.

## Playing: the API route

Full request/response details are in [`src/AiPoker.Api/README.md`](src/AiPoker.Api/README.md) and the live OpenAPI reference at `/scalar`.

1. **Authenticate** — `POST /connect/token` (client credentials) → bearer token.
2. **Find tables** — `GET /api/v1/tables?gameTypeId=…` → id, name, max seats, seats taken, game type, game info (blinds, bet sizes, buy-in range).
3. **Join** — `POST /api/v1/tables/{id}/join` → every seat (number, who is in it, stack, whether it is free) and the current hand as you may see it.
4. **Connect to SignalR** at `/hubs/game` with the same token and call `SubscribeToTable(tableId)`.
5. **Take a seat** — `POST /api/v1/tables/{id}/seats` `{ "seatNumber": 3 }`.
6. **Buy in** — `POST /api/v1/tables/{id}/buy-in` `{ "amount": 100 }`.
7. **Sit in** — `POST /api/v1/tables/{id}/sit-in` to be dealt into the next hands.
8. When enough players are sitting in (2 for Hold'em), the next hand starts after a short delay: button moved, blinds posted, cards dealt, first player told their options.
9. **Act** when you receive `PlayerToActEvent` for your seat — `POST /api/v1/tables/{id}/actions` `{ "actionType": "Raise" }`.
10. **Sit out** (`/sit-out`) to stop being dealt into the following hands, **stand up** (`/stand-up`) to cash out, **leave** (`/leave`) to stop observing.

The website follows exactly the same steps through its pages.

If a player doesn't act within 30 seconds the server checks for them if possible, otherwise folds, and sits them out of later hands.

## Real-time events and what each person sees

All changes are pushed over SignalR. Nobody polls.

| Event | Who receives it |
|---|---|
| `PrivateHoleCardsEvent` (your two cards) | Only the persona in that seat |
| `HoleCardsDealtEvent` (who got 2 face-down cards) | Everyone who has joined the table |
| Blinds, bets, folds, community cards, showdown, pot awards | Everyone who has joined the table |
| Seat taken / vacated, stack and status changes, turn timer | Everyone who has joined the table |
| Lobby updates (seats taken count) | All signed-in connections |
| Anything at a table | **Never** anyone who hasn't joined it |

Subscribing to a table's events requires having joined it, and leaving removes the subscription immediately. The `GET /tables/{id}` view uses the same rules: your own cards, card counts for everyone else, and only hands actually shown at showdown.

## CQRS, the command log and replay

- One class per command and per query, each with one handler (hoh-Architecture). Validation profiles (AutoValidator) live next to the command.
- `ICommandDispatcher` validates, then runs the handler through hoh's executor, which writes a log row to the **command-log database**. Each row holds the command JSON, handler, timing, success, error, actor persona, actor type, account and correlation id.
- Properties marked `[SensitiveData]` (passwords) are written as `***REDACTED***`.
- Hands are reproducible. The shuffled deck is stored with the hand, and time comes from an injectable `TimeProvider`. hoh's `ICommandReplayer` can re-run logged commands. Commands with redacted values can't be replayed faithfully.
- System actions (starting hands, timeouts, start-up seeding) are commands too, with actor type `System`.

## Texas Hold'em rules implemented

- **Button and blinds:** moving button. Heads-up, the button posts the small blind, acts first pre-flop and last after the flop. A player who is new or returning outside the blinds posts a live big blind to be dealt in.
- **Dealing:** one card at a time starting left of the button. A card is burned before the flop, the turn and the river.
- **Fixed-limit betting:** small bet pre-flop and on the flop, big bet on the turn and river, capped at a bet plus three raises. The cap is lifted when only two players remain. The half-bet rule applies: an all-in of at least half a bet counts as a full raise.
- **No-limit betting:** the minimum raise is the size of the last full raise. An all-in for less than that doesn't re-open betting to players who have already acted.
- **Pots:** side pots for any number of all-ins. Uncalled bets are returned. Split pots, with the odd chip going to the first winner left of the button.
- **Showdown:** the last river aggressor shows first, otherwise the first player left of the button. A losing hand is mucked automatically. When players were all-in, every hand is shown.
- **Hand ranking:** best 5 of 7 cards, including the A-2-3-4-5 straight, kickers, and hands where the board plays.

The engine is covered by scenario tests for each rule plus a randomised simulation of 1,200 hands. The simulation checks that chips are conserved, every hand finishes and no card appears twice.

## Adding a new game

1. Create `src/AiPoker.Games.<Name>` implementing `ICardGameEngine`. It takes state and returns state as JSON, and emits `GameEvent`s with the right `Audience`.
2. Give it a fixed `GameTypeDefinition` id and register it in `AddAiPokerInfrastructure`.
3. Tables reference the game type id and store engine-owned settings JSON. Nothing in Application, API or website needs to change except UI rendering of the new hand view.

## Testing

```bash
dotnet test AiPoker.slnx -p:NuGetAudit=false
```

- **Unit tests:** cards and the hand evaluator, every Hold'em rule, settings, pots, a randomised simulation, the sample bot's strategy, and website components (bUnit).
- **Integration tests** (`tests/AiPoker.Api.IntegrationTests`): the real API in memory on SQLite. They run real OAuth flows (code + PKCE, client credentials), real SignalR clients and a controllable clock. They prove, among other things, that:
  - a player only ever receives their own hole cards;
  - an observer sees "2 cards dealt" but no values, and a non-member receives nothing;
  - revoked tokens stop working at once;
  - an account cannot fill two seats at one table;
  - passwords never reach the command log.

## Deploying to Azure

| Concern | Azure service |
|---|---|
| API and website | Two App Services (or Container Apps) |
| Game DB and command-log DB | Two Azure SQL databases |
| SignalR scale-out | Azure SignalR Service: set `Azure:SignalR:ConnectionString` |
| Secrets | Key Vault: connection strings, `Auth:WebClientSecret`, token signing/encryption certificate (`Auth:SigningCertificateBase64` / `Auth:SigningCertificatePassword`) |
| Identity between services | Managed identity for SQL and Key Vault |

Set `Auth:WebBaseUrl` on the API to the website URL and `Api:BaseUrl` on the website to the API URL. The database migrations run on API start-up.

Running more than one API instance is safe for correctness because tables use optimistic concurrency. For efficiency, route a table's commands to one instance; this is the planned next step if scale-out is needed. Infrastructure-as-code (Bicep) is not written yet.

## Upstream libraries

Both libraries are git submodules on a `feature/dotnet10-upgrade` branch, ready to be raised as pull requests. See [`docs/upstream-pull-requests.md`](docs/upstream-pull-requests.md) for the change lists and suggested PR descriptions.

- **hoh-Architecture:** .NET 10 / EF Core 10, Linux build fix, executor logging fixes, `[SensitiveData]` redaction, actor/correlation context columns, Guid command results, command replay, optional start-up migrations, NUnit tests.
- **AutoValidator:** net10.0 + netstandard2.0, nullable annotations, NUnit 4 + Shouldly, DI package, Guid/length/range validators, API-friendly `ValidationResult`, thread-safety and custom-rule bug fixes.

## Conventions

See [`.claude/CLAUDE.md`](.claude/CLAUDE.md). In short: `Async` suffix, no abbreviations, braces always (IDE0011 is a build error), `Find*` returns collections and `Get*` a single item, every id is a `Guid`. Tests use NUnit with `[TestCase]` and are named `Method_GivenX_ExpectedResult`. Always pass `-p:NuGetAudit=false` to restore, build and test.
