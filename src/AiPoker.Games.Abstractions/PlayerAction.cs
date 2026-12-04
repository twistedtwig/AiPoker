namespace AiPoker.Games.Abstractions;

/// <param name="Amount">Total street contribution to bet/raise to. Ignored by fixed-limit games.</param>
public sealed record PlayerAction(int SeatNumber, PlayerActionType Type, long Amount = 0);
