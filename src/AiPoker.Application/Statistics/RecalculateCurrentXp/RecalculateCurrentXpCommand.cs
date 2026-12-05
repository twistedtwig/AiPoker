using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Statistics.RecalculateCurrentXp;

/// <summary>System command: applies XP decay to every persona with XP, then updates their level.</summary>
public sealed record RecalculateCurrentXpCommand(ActorContext Actor) : ICommand;
