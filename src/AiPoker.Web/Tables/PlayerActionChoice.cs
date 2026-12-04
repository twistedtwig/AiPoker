using AiPoker.Games.Abstractions;

namespace AiPoker.Web.Tables;

public sealed record PlayerActionChoice(PlayerActionType ActionType, long Amount);
