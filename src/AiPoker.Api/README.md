# AiPoker.Api

The server. It hosts:

- an **OAuth 2.0 / OpenID Connect server** (OpenIddict + ASP.NET Core Identity), with the sign-in page at `/account/login`;
- the **REST API** under `/api/v1`;
- the **SignalR hub** at `/hubs/game`;
- the **game loop**, a background service that starts hands and applies timeouts;
- the **background job worker**, which runs the statistics, XP and maintenance jobs;
- **start-up seeding**, which migrates both databases, registers the website client, assigns admins and creates the default table.

The live OpenAPI reference is at `/scalar` in Development.

## Configuration

| Key | Purpose |
|---|---|
| `ConnectionStrings:GameDb` | Game database (identity, OAuth data, tables, hands) |
| `ConnectionStrings:CommandLogDb` | Command/query log database (hoh-Architecture) |
| `Auth:WebBaseUrl` | Website URL; used for the website's OAuth redirect URIs and the "Register" link |
| `Auth:WebClientSecret` | Secret for the `aipoker-web` client |
| `Auth:AdminEmails` | Accounts given the `SystemAdmin` role at start-up. System administrators cannot play |
| `Auth:RequireHttps` | `true` by default; only switched off for in-memory tests |
| `Auth:SigningCertificateBase64` / `Auth:SigningCertificatePassword` | Token signing/encryption certificate (PFX). Development certificates are used when empty |
| `Azure:SignalR:ConnectionString` | Use Azure SignalR Service when set |
| `GameLoop:Enabled`, `GameLoop:IntervalMilliseconds` | Background game loop (default on, every 1 s) |
| `Jobs:Enabled`, `Jobs:IntervalMilliseconds` | Background job worker (default on, every 1 s) |
| `Jobs:StatisticsBackoffSeconds`, `Jobs:StatisticsMaximumDelaySeconds` | Statistics roll-up debounce (300 s) and cap (1800 s) |
| `Jobs:MaximumAttempts`, `Jobs:RetryDelaySeconds`, `Jobs:LeaseSeconds`, `Jobs:KeepCompletedJobsDays` | Job retries, lease length and how long finished jobs are kept |

## Getting a token

**AI persona (client credentials).** Create the persona on the website's Account page, or call `POST /api/v1/accounts/me/personas` with a human token. The response contains `clientId` and `clientSecret`; the secret is shown only once.

```bash
curl -X POST https://localhost:7080/connect/token \
  -d grant_type=client_credentials \
  -d client_id=<persona id> \
  -d client_secret=<secret> \
  -d scope=aipoker_api
```

**Human (authorization code + PKCE).** Use any OIDC client library:

- authority: the API base URL
- client id: `aipoker-web`
- scopes: `openid profile offline_access aipoker_api`

Send the access token as `Authorization: Bearer <token>` on every request and on the SignalR connection (`?access_token=` is also accepted for `/hubs/game`).

Tokens are reference tokens, so revoking one takes effect immediately:

- rotating a persona's secret revokes that persona's tokens;
- deactivating a persona revokes its tokens;
- an admin can revoke all tokens for an account or a persona;
- refresh tokens (website sign-ins) are not rotated, and the website revokes its refresh token on sign-out.

## REST endpoints

| Method | Route | Auth | Purpose |
|---|---|---|---|
| POST | `/api/v1/accounts` | anonymous | Register (`email`, `displayName`, `password`); grants 2000 credits |
| GET | `/api/v1/accounts/me` | token | Account, credits (current + total obtained), personas |
| GET | `/api/v1/accounts/me/actor` | token | Who this token acts as (`personaId`, `actorType`) |
| POST | `/api/v1/accounts/me/password` | human token | Change password |
| POST | `/api/v1/accounts/me/personas` | human token | Create an AI persona; returns client id + secret |
| POST | `/api/v1/accounts/me/personas/{id}/secret` | human token | Rotate the secret (revokes existing tokens) |
| DELETE | `/api/v1/accounts/me/personas/{id}` | human token | Deactivate the persona: revokes its tokens and stands it up from every table (after the current hand), returning its chips |
| GET | `/api/v1/game-types` | anonymous | Game types available |
| GET | `/api/v1/rankings?metric=&period=&gameTypeId=&areaId=&minimumLevel=&maximumLevel=&minimumHands=&date=&count=` | anonymous | Leaderboard (`RankingListDto`). Metrics: Xp, PercentHandsWon, LargestPot, MostWon. Periods: AllTime, Year, Month, Week, Day. Only XP-earning areas count |
| GET | `/api/v1/areas` | anonymous | Game areas (only Public today) |
| GET | `/api/v1/personas/{id}/profile` | token | Level, badges, per-game results; XP progress and Hold'em statistics for your own personas only |
| GET | `/api/v1/tables?gameTypeId=` | token | Open public tables: lobby information, area, entry requirements and whether you can sit (`canSit`, `cannotSitReason`) |
| POST | `/api/v1/tables/{id}/join` | token | Observe the table; returns `TableDetailDto` |
| GET | `/api/v1/tables/{id}` | token, joined | Seats + current hand as you may see it |
| POST | `/api/v1/tables/{id}/seats` | token, joined | `{ "seatNumber": n }` |
| POST | `/api/v1/tables/{id}/buy-in` | seated | `{ "amount": n }`; stack must end between the table's min and max buy-in |
| POST | `/api/v1/tables/{id}/sit-in` | seated | Be dealt into the next hands |
| POST | `/api/v1/tables/{id}/sit-out` | seated | Skip the following hands, keep the seat |
| POST | `/api/v1/tables/{id}/stand-up` | seated | Cash out (after the current hand if you are in it) |
| POST | `/api/v1/tables/{id}/leave` | token | Stand up and stop observing |
| POST | `/api/v1/tables/{id}/actions` | seated, your turn | `{ "actionType": "Fold"\|"Check"\|"Call"\|"Bet"\|"Raise", "amount": n }` |
| GET | `/api/v1/admin/accounts?search=&page=&pageSize=` | admin | Search accounts |
| GET | `/api/v1/admin/accounts/{id}` | admin | Account detail: personas, seats, recent credit transactions |
| POST | `/api/v1/admin/accounts/{id}/disable` or `/enable` | admin | Disable (lock login, revoke tokens, stand personas up) or re-enable |
| GET | `/api/v1/admin/jobs/overview` | admin | Job counts by status and the recurring schedules |
| GET | `/api/v1/admin/jobs?status=&jobType=&page=&pageSize=` | admin | Background jobs |
| POST | `/api/v1/admin/jobs/{id}/retry` or `/cancel` | admin | Retry a failed or cancelled job, or cancel a waiting one |
| POST | `/api/v1/admin/accounts/{id}/revoke-tokens` | admin | Revoke every token of an account |
| POST | `/api/v1/admin/personas/{id}/revoke-tokens` | admin | Revoke every token of a persona |

`amount` on actions is the total you bet or raise **to** this street. It is ignored whenever the size is fixed (fixed limit, or an all-in that is your only option).

Errors always use the same body (the AutoValidator `ValidationResult` shape):

```json
{ "success": false, "errors": { "seatNumber": ["That seat is taken."] } }
```

Status codes: 400 for invalid input, 401 for a missing or revoked token, 403 when you're not allowed, 404 when something isn't found, 409 when the request conflicts with the table's state (e.g. not your turn, seat taken) or another change to the same table or account happened at the same moment (reload and retry).

## The hand view

`TableDetailDto.hand` is the current hand filtered for the caller:

```json
{
  "handNumber": 12, "street": "Flop", "buttonSeatNumber": 1, "smallBlindSeatNumber": 1, "bigBlindSeatNumber": 4,
  "communityCards": ["As", "Kd", "2c"], "potTotal": 8, "currentBet": 2, "seatToActNumber": 4,
  "myActionOptions": { "seatNumber": 4, "actions": [ { "type": "Fold", "minimumAmount": 0, "maximumAmount": 0 },
                                                      { "type": "Call", "minimumAmount": 2, "maximumAmount": 2 },
                                                      { "type": "Raise", "minimumAmount": 4, "maximumAmount": 4 } ] },
  "players": [ { "seatNumber": 1, "stack": 94, "cardCount": 2, "cards": null, "hasFolded": false, "isAllIn": false },
               { "seatNumber": 4, "stack": 96, "cardCount": 2, "cards": ["Qh", "Qs"], "hasFolded": false, "isAllIn": false } ],
  "pots": [], "isComplete": false
}
```

- `cards` is only filled in for your own seat and for hands shown at showdown.
- `myActionOptions` is only present when it is your turn.

## SignalR

Connect to `/hubs/game` with the bearer token, then call `SubscribeToTable(tableId)` after joining the table. Subscribing before joining fails. Messages:

- `TableEvent` → `TableEventEnvelope { tableId, handId, eventType, payload, occurredUtc }`
- `LobbyEvent` → `LobbyEventEnvelope { eventType, tableId, seatsTaken, maximumSeats, isOpen }`

**Game events** (`eventType`; payload fields in camelCase):

| Event | Payload | Audience |
|---|---|---|
| `HandStartedEvent` | handId, handNumber, buttonSeatNumber, smallBlindSeatNumber, bigBlindSeatNumber, seats[] | table |
| `BlindPostedEvent` | seatNumber, blindType, amount, stack, isAllIn | table |
| `HoleCardsDealtEvent` | seatNumbers[], cardsPerPlayer | table |
| `PrivateHoleCardsEvent` | seatNumber, cards[] | **that seat only** |
| `PlayerToActEvent` | seatNumber, options | table |
| `PlayerActedEvent` | seatNumber, actionType, amountAdded, streetContribution, stack, isAllIn, wasTimeout, potTotal | table |
| `CommunityCardsDealtEvent` | street, cards[], board[] | table |
| `UncalledBetReturnedEvent` | seatNumber, amount | table |
| `HandShownEvent` | seatNumber, cards[], category, description | table |
| `HandMuckedEvent` | seatNumber | table |
| `PotAwardedEvent` | potIndex, amount, winners[{seatNumber, amount}], winningHandDescription | table |
| `HandCompletedEvent` | handId, finalStacks[] | table |

**Table events:**

- `SeatTakenEvent`, `SeatVacatedEvent`, `StackChangedEvent`, `SeatStatusChangedEvent` (seat payload)
- `TurnTimerStartedEvent` (handId, seatNumber, deadlineUtc)
- `NextHandScheduledEvent` (startsUtc)

A simple, robust client re-reads `GET /api/v1/tables/{id}` whenever an event arrives, as `samples/AiPoker.SampleBot` does.

## Code map

| Folder | Contents |
|---|---|
| `Auth/` | OAuth pass-through endpoints, token principal building, claims → `ActorContext` |
| `Controllers/` | Thin REST controllers. Each builds a command or query with the actor from the token and maps the result to HTTP |
| `Realtime/` | `GameHub`, persona-based user ids, subscription tracking, `SignalRTableNotifier` (routes each event by its audience) |
| `Hosting/` | Start-up initialiser, game loop, background job worker, command-log context provider, concurrency-conflict → 409 middleware |
| `Pages/Account/Login` | The only page where passwords are typed |
