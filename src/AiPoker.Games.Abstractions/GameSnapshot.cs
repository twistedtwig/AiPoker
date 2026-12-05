namespace AiPoker.Games.Abstractions;

public sealed record GameSnapshot(
    bool IsComplete,
    int ButtonSeatNumber,
    int? SeatToActNumber,
    ActionOptions? ActionOptions,
    IReadOnlyList<GameSeatSnapshot> Seats);
