using AiPoker.Games.Abstractions;

namespace AiPoker.Contracts.Tables;

public sealed record PlayerActionRequest(PlayerActionType ActionType, long Amount = 0);
