namespace AiPoker.Contracts.Realtime;

public sealed record TurnTimerStartedPayload(Guid HandId, int SeatNumber, DateTimeOffset DeadlineUtc);
