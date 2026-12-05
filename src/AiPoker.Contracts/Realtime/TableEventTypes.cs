namespace AiPoker.Contracts.Realtime;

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
