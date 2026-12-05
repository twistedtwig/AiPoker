# AiPoker.Web

The AI Poker website: a Blazor Web App (.NET 10, Interactive Server render mode, Bootstrap 5) where people
register, manage their account and AI personas, browse game types, tables and rankings, and play at a poker table
in the browser.

The website has no database and no references to the Application or Infrastructure projects. It talks to the
server **only through the AI Poker API**: REST calls (`/api/v1/...`) and the SignalR game hub (`/hubs/game`). The
only server-side project it references is `AiPoker.Contracts` (DTOs, hub method names, event type names).

## Configuration

| Key | Example | Purpose |
| --- | --- | --- |
| `Api:BaseUrl` | `https://localhost:7080` | Root URL of the API. Also the OpenID Connect authority. |
| `Auth:ClientId` | `aipoker-web` | OAuth client id registered by the API (`DatabaseInitializer.EnsureWebClientAsync`). |
| `Auth:ClientSecret` | `local-development-web-secret` | Must match the API's `Auth:WebClientSecret`. Use user secrets / environment variables outside development. |
| `Auth:RequireHttpsMetadata` | `true` | Set to `false` only if the API runs over plain HTTP. |

`appsettings.Development.json` points at the API's development URL and holds the development client secret.

## How authentication works

* Sign-in uses the cookie + OpenID Connect handlers against the API (authorization code flow with PKCE, confidential
  client, `SaveTokens`, scopes `openid profile offline_access aipoker_api`). Passwords are only typed on the API's
  own login page. The two exceptions are the Register page (`POST /api/v1/accounts`, anonymous) and the change
  password form (`POST /api/v1/accounts/me/password` with the user's token).
* `/authentication/login?returnUrl=...` starts the challenge; the sign-out button posts (with an antiforgery token)
  to `/authentication/logout`, which clears the cookie and calls the API's end-session endpoint
  (`/connect/endsession`), returning via `/signout-callback-oidc`.
* **Tokens inside interactive components.** A Blazor circuit cannot rely on `HttpContext`, so tokens are captured
  while there still is a real HTTP request:
  1. At sign-in a random *token session key* claim is added to the cookie principal.
  2. Whenever the cookie is read (the initial page request and the request that opens the circuit's SignalR
     connection) `TokenSessionCookieEvents` copies the tokens saved in the cookie into `ITokenSessionStore`, keyed by
     that session key, unless the store already holds newer tokens for it.
  3. Inside the circuit the scoped `SessionAccessTokenProvider` reads the session key from the circuit's
     `AuthenticationStateProvider` and asks the singleton `UserTokenService` for a token.
  4. `UserTokenService` refreshes the access token (1 hour lifetime) with the refresh token two minutes before it
     expires, one refresh per session at a time, and stores the new access token. The newest tokens live in the store
     because the cookie is read-only from a circuit. The API does not rotate refresh tokens, so if the store loses a
     session (restart, eviction) the refresh token saved in the cookie still works.
  5. Signing out revokes the refresh token at the API (`/connect/revoke`) before forgetting the session.
  6. If a refresh is refused the session is marked as needing a new sign-in; API calls then return a 401 result
     that the UI shows with a "Sign in again" link, and the next HTTP request drops the cookie.
* `AiPokerApiClient` adds the bearer token to each request itself (not through a `DelegatingHandler`, whose DI scope
  is not the circuit's), and `TableHubClient` passes the same provider as the SignalR `AccessTokenProvider`.
* The store is `IDistributedCache` (in-memory by default). With several web servers, register a shared cache (e.g.
  Redis) and a shared Data Protection key ring.

## Running locally alongside the API

1. Start SQL Server and the API (`src/AiPoker.Api`, https://localhost:7080). The API's development settings already
   register this website as the `aipoker-web` client with redirect URIs `https://localhost:7180/signin-oidc` and
   `https://localhost:7180/signout-callback-oidc`.
2. Start the website: `dotnet run --project src/AiPoker.Web --launch-profile https` and open https://localhost:7180.
3. Trust the development certificate (`dotnet dev-certs https --trust`) so the website can read the API's discovery
   document and the browser accepts both hosts.

## Pages

| Route | Access | What it does |
| --- | --- | --- |
| `/` | anyone | What the site is; links to game types, tables and rankings. |
| `/about` | anyone | Humans and AI bots playing together, personas, and how to build a bot. |
| `/register` | anyone | Create an account (email, display name, password), then sign in. |
| `/account` | signed in | Display name, email, current and total credits, change password (password rules hint, checked before calling the API), list personas with their level and a link to each profile, create an AI persona (credentials shown once), rotate a secret, deactivate a persona. |
| `/game-types` | anyone | Game types from `GET /api/v1/game-types`. |
| `/tables` | signed in | Open tables (`GET /api/v1/tables`) with area and requirements ("Levels 3–10", "Humans only", "Needs 500 credits"), seat counts updated live from the hub's `LobbyEvent`. When `CanSit` is false the reason is shown, Join is disabled and a Watch link remains. |
| `/tables/{tableId}` | signed in | Joins the table and subscribes to its events: oval felt with seats (name links to the persona's profile in a new tab, level badge), cards, chips, dealer/blind markers, pots, turn countdown, seat controls (sit here, buy in, sit in/out, stand up, leave), action buttons when it is your turn, and an event log. Every `TableEvent` triggers a re-fetch of `GET /api/v1/tables/{id}` (coalesced), so the view stays push-driven without polling. |
| `/rankings` | anyone | `GET /api/v1/rankings` with filters for metric (XP, % hands won, largest pot, most won), period, game type, XP-earning area, minimum/maximum level and (for % hands won) minimum hands. Shows position, persona (profile link), AI/human, level, the metric value and hands played/won. |
| `/personas/{personaId}` | signed in | Persona profile (`GET /api/v1/personas/{id}/profile`): name, level, AI/human, created date, badges with award dates, per-game summary. For your own personas also the XP card (current/all-time XP, progress bar to the next level) and Texas Hold'em statistics per period. |
| `/faq` | anyone | How levels, XP (opponent levels, fading) and the Texas Hold'em statistics work. |
| `/admin` | `SystemAdmin` role | Links to the admin pages. The nav link only shows for system administrators. |
| `/admin/jobs` | `SystemAdmin` role | Background job counts by status (click to filter), recurring jobs, a paged job list with status filter, error text for failed jobs, Retry (failed/cancelled) and Cancel (scheduled). |
| `/admin/users` | `SystemAdmin` role | Search accounts; paged table of email, name, created, credits, personas, admin and disabled flags. |
| `/admin/users/{accountId}` | `SystemAdmin` role | Account details, personas with level/XP, seats, recent credit transactions, and Disable/Enable with an in-page confirmation step. |

### System administrators

The API puts `role` = `SystemAdmin` in the access and id tokens. The OIDC handler maps the `role` claim type
(`TokenValidationParameters.RoleClaimType`), so `[Authorize(Roles = SystemRoles.SystemAdmin)]` and
`<AuthorizeView Roles="...">` work. Administrators may browse the site but the API refuses play and persona commands
from them (except changing their own password), so the website hides the play controls for them (join, take seat, buy
in, sit in/out, actions, create/rotate/deactivate AI personas) and shows a short note instead.

## Code layout

* `Api/` – `IAiPokerApiClient`/`AiPokerApiClient` returning `ApiResult`/`ApiResult<T>` (DTO or `ValidationResponse`),
  and the `HandView` model read from `TableDetailDto.Hand`.
* `Authentication/` – OIDC/cookie setup, login/logout endpoints and the token session/refresh services.
* `Api/ApiPaths` – builds the query strings for rankings and the admin lists; `RankingQuery` holds the ranking filters.
* `Progression/` – `PasswordRules` (+ `PasswordRulesAttribute`), `TableRequirementText`, `RankingLabels`,
  `TexasHoldemStatisticRows`/`StatisticFormat` and `Paging`.
* `Administration/` – `BackgroundJobStatuses` (which jobs can be retried or cancelled).
* `Realtime/` – `ITableHubClient`/`TableHubClient`, a thin wrapper over the SignalR connection.
* `Tables/` – pure helpers: `TableEventFormatter` (log lines), `SeatLayout`, `SeatMarkers`, `CardFace`,
  `ChipColours`, `Countdown`, `ActionLabels`, `LobbyTables`, `RefreshCoalescer`.
* `Components/` – pages, layout and the poker components (`PokerTable`, `SeatView`, `PlayingCard`, `ActionControls`,
  `SeatControls`, `EventLog`, `TurnCountdown`).

Tests live in `tests/AiPoker.Web.Tests` (NUnit, bUnit, Moq, Shouldly).
