namespace AiPoker.Contracts.Realtime;

/// <summary>SignalR hub contract. Connect to <see cref="HubPath"/> with the same bearer token as the REST API.</summary>
public static class GameHubContract
{
    public const string HubPath = "/hubs/game";

    /// <summary>Client → server: start receiving a table's events. Only allowed after joining the table.</summary>
    public const string SubscribeToTable = "SubscribeToTable";

    public const string UnsubscribeFromTable = "UnsubscribeFromTable";

    /// <summary>Server → client: one event at a table. Payload shape depends on <see cref="TableEventEnvelope.EventType"/>.</summary>
    public const string TableEvent = "TableEvent";

    /// <summary>Server → client: lobby-level change (table opened, seats taken). Carries no in-hand information.</summary>
    public const string LobbyEvent = "LobbyEvent";
}
