namespace AiPoker.Contracts.Realtime;

public sealed record LobbyEventEnvelope(string EventType, Guid TableId, int SeatsTaken, int MaximumSeats, bool IsOpen);
