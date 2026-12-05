using AiPoker.Application.Common;
using AiPoker.Domain;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Tables.EnsureArea;

/// <summary>System command run at start-up: creates an area (the Public area for now) if it does not exist.</summary>
public sealed record EnsureAreaCommand(ActorContext Actor, Guid AreaId, AreaType Type, string Name, bool EarnsXp) : ICommand;
