using System.Text.Json;

namespace AiPoker.Contracts;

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

public sealed record TableEventEnvelope(
    Guid TableId,
    Guid? HandId,
    string EventType,
    JsonElement Payload,
    DateTimeOffset OccurredUtc);

public sealed record LobbyEventEnvelope(string EventType, Guid TableId, int SeatsTaken, int MaximumSeats, bool IsOpen);

/// <summary>Table-level (non-game) event names sent in <see cref="TableEventEnvelope.EventType"/>.</summary>
public static class TableEventTypes
{
    public const string SeatTaken = "SeatTakenEvent";
    public const string SeatVacated = "SeatVacatedEvent";
    public const string StackChanged = "StackChangedEvent";
    public const string SeatStatusChanged = "SeatStatusChangedEvent";
    public const string TurnTimerStarted = "TurnTimerStartedEvent";
    public const string NextHandScheduled = "NextHandScheduledEvent";
    public const string HandCancelled = "HandCancelledEvent";
}

public sealed record SeatChangedPayload(int SeatNumber, Guid? PersonaId, string? PersonaName, bool IsAi, long Stack, string Status);

public sealed record TurnTimerStartedPayload(Guid HandId, int SeatNumber, DateTimeOffset DeadlineUtc);

public sealed record NextHandScheduledPayload(DateTimeOffset StartsUtc);
