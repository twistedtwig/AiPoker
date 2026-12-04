# AiPoker.Domain

Plain entities. Every id is a `Guid`.

| Entity | Notes |
|---|---|
| `Account` | Shares its id with the login identity. Holds `CurrentCredits` and `TotalCreditsObtained`, and the methods that change them (grant, move to table, return from table). Each returns a `CreditTransaction` ledger row |
| `Persona` | `Human` (exactly one per account) or `Ai` (up to 10). The persona is who acts at a table |
| `Table` | Name, game type, min players, max seats, public/open flags, engine-owned settings JSON, current hand, next hand time, button position. `Version` is an optimistic concurrency token |
| `Seat` | Who sits there, stack, status (`Empty`, `Seated`, `Playing`, `SittingOut`), entry-blind and leave-after-hand flags |
| `TableObserver` | Personas who have joined a table and may see its events |
| `Hand` | Engine state JSON (secret: includes the deck), whose turn, deadline, status |
| `HandAction` | Audit of each action: who, actor type (`Human`, `Ai`, `System`), what, timeout or not |
| `HandResult` | Net credits per persona per hand; feeds the rankings |
