# AiPoker.Infrastructure

Persistence and identity.

- `Persistence/AppDbContext`: the game database. It holds ASP.NET Identity, the OpenIddict stores (applications, authorizations, scopes, tokens) and the domain tables. Notable constraints:
  - unique seat per table;
  - unique `(TableId, AccountId)` on occupied seats (one seat per account per table);
  - unique persona names;
  - a concurrency token on tables.
- `Persistence/Migrations`: SQL Server migrations. To add one:
  ```bash
  dotnet ef migrations add <Name> -p src/AiPoker.Infrastructure -s src/AiPoker.Infrastructure -o Persistence/Migrations
  ```
  This uses `DesignTimeAppDbContextFactory`, so no database is needed. The API applies migrations at start-up.
- `Identity/`:
  - `IdentityService` (users, passwords);
  - `OpenIddictAiClientRegistry` (each AI persona is a confidential client; the client id is the persona id);
  - `OpenIddictTokenRevocationService` (revokes by persona, or by every persona of an account);
  - `AiPokerClaims` (claim names).
- `AddAiPokerInfrastructure()` registers the game engines (fixed-limit and no-limit Hold'em with the cryptographic shuffler) and these services.

The command log uses hoh-Architecture's own `LoggingDbContext` in a separate database. The API wires it up.
