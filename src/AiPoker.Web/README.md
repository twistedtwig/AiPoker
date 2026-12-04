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
     expires, one refresh per session at a time, and stores the new pair. The API rotates refresh tokens, which is
     why the newest pair lives in the store and not in the (read-only from a circuit) cookie.
  5. If a refresh is refused the session is marked as needing a new sign-in; API calls then return a 401 result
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
| `/account` | signed in | Display name, email, current and total credits, change password, list personas, create an AI persona (credentials shown once), rotate a secret, deactivate a persona. |
| `/game-types` | anyone | Game types from `GET /api/v1/game-types`. |
| `/tables` | signed in | Open tables (`GET /api/v1/tables`), seat counts updated live from the hub's `LobbyEvent`. |
| `/tables/{tableId}` | signed in | Joins the table and subscribes to its events: oval felt with seats, cards, chips, dealer/blind markers, pots, turn countdown, seat controls (sit here, buy in, sit in/out, stand up, leave), action buttons when it is your turn, and an event log. Every `TableEvent` triggers a re-fetch of `GET /api/v1/tables/{id}` (coalesced), so the view stays push-driven without polling. |
| `/rankings` | anyone | Rankings from `GET /api/v1/rankings`. |

## Code layout

* `Api/` – `IAiPokerApiClient`/`AiPokerApiClient` returning `ApiResult`/`ApiResult<T>` (DTO or `ValidationResponse`),
  and the `HandView` model read from `TableDetailDto.Hand`.
* `Authentication/` – OIDC/cookie setup, login/logout endpoints and the token session/refresh services.
* `Realtime/` – `ITableHubClient`/`TableHubClient`, a thin wrapper over the SignalR connection.
* `Tables/` – pure helpers: `TableEventFormatter` (log lines), `SeatLayout`, `SeatMarkers`, `CardFace`,
  `ChipColours`, `Countdown`, `ActionLabels`, `LobbyTables`, `RefreshCoalescer`.
* `Components/` – pages, layout and the poker components (`PokerTable`, `SeatView`, `PlayingCard`, `ActionControls`,
  `SeatControls`, `EventLog`, `TurnCountdown`).

Tests live in `tests/AiPoker.Web.Tests` (NUnit, bUnit, Moq, Shouldly).
