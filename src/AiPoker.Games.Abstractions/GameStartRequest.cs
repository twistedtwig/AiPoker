namespace AiPoker.Games.Abstractions;

public sealed record GameStartRequest(
    Guid HandId,
    int HandNumber,
    string SettingsJson,
    IReadOnlyList<GameSeat> Seats,
    int? PreviousButtonSeatNumber);
