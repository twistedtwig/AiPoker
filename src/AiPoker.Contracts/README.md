# AiPoker.Contracts

The public shape of the API, shared by the API, the website and .NET bots. One type per file, grouped by area:

- `Accounts/` (`AiPoker.Contracts.Accounts`): registration, password change, account, personas, AI credentials, current actor.
- `Tables/` (`AiPoker.Contracts.Tables`): game types, table summaries (lobby) with entry requirements, table detail with seats and the viewer's hand, seat/buy-in/action requests.
- `Progression/` (`AiPoker.Contracts.Progression`): rankings, areas, levels/XP, badges, statistics and persona profiles.
- `Admin/` (`AiPoker.Contracts.Admin`): paged results, background jobs and account administration.
- `Realtime/` (`AiPoker.Contracts.Realtime`): SignalR hub path and method names, the `TableEventEnvelope` / `LobbyEventEnvelope` messages, table event type names and payloads.
- `ValidationResponse.cs`: the error body for every failed request. `ApiRoutes.cs`: route constants.

Bots in other languages can use the OpenAPI document (`/openapi/v1.json`) and the event tables in `src/AiPoker.Api/README.md`.
