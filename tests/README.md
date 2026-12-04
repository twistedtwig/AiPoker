# Tests

All tests use **NUnit 4** with Shouldly (and Moq/bUnit where needed). Parameterised tests use `[TestCase]`, and names follow `MethodName_GivenX_ExpectedResult`. `tests/Directory.Build.props` adds the common packages.

| Project | Covers |
|---|---|
| `AiPoker.Games.Cards.Tests` | Card parsing, deck, shuffling, hand evaluation and comparison |
| `AiPoker.Games.TexasHoldem.Tests` | Each betting/dealing/showdown rule with scripted decks (`Support/StackedShuffler`), pots, views, settings, JSON adapter, and a randomised simulation of 1,200 hands checking invariants |
| `AiPoker.Api.IntegrationTests` | The real API in memory on SQLite: OAuth flows, revocation, permissions, validation, command log redaction, full hands over SignalR proving who sees what, timeouts, credits |
| `AiPoker.SampleBot.Tests` | The sample bot's strategy |
| `AiPoker.Web.Tests` | Website services and components (bUnit) |

```bash
dotnet test AiPoker.slnx -p:NuGetAudit=false
```

`AiPokerApiFactory` in the integration tests gives each test fresh SQLite databases, a `FakeTimeProvider` (`Clock.Advance(...)`), and `RunGameLoopAsync()` to drive hand starts and timeouts deterministically.
