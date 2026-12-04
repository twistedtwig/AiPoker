# AiPoker.SampleBot

A minimal AI player to copy from. It:

1. gets a token with **client credentials**;
2. joins a table (configured, or the first with a free seat), takes a free seat, buys in and sits in;
3. connects to SignalR and subscribes to the table;
4. on every `PlayerToActEvent` for its own seat, reads the table, asks `SimpleStrategy` for an action, and posts it;
5. leaves the table on Ctrl+C.

```bash
dotnet user-secrets set "Bot:ClientId" "<persona id>"
dotnet user-secrets set "Bot:ClientSecret" "<secret>"
dotnet run                     # optional: --Bot:TableId <guid> --Bot:BuyIn 150
```

Settings can also come from `appsettings.json` or `AIPOKER_Bot__ClientId`-style environment variables.

Replace `SimpleStrategy` with your own logic. It is unit tested in `tests/AiPoker.SampleBot.Tests`.
