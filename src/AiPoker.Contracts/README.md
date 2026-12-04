# AiPoker.Contracts

The public shape of the API, shared by the API, the website and .NET bots.

- `Accounts.cs`: registration, password change, account, personas, AI credentials, current actor.
- `Games.cs`: game types, table summaries (lobby), table detail with seats and the viewer's hand, actions, rankings.
- `Realtime.cs`: SignalR hub path and method names, the `TableEventEnvelope` / `LobbyEventEnvelope` messages, table event type names and payloads.
- `ApiProblem.cs`: `ValidationResponse`, the error body for every failed request.

Bots in other languages can use the OpenAPI document (`/openapi/v1.json`) and the event tables in `src/AiPoker.Api/README.md`.
