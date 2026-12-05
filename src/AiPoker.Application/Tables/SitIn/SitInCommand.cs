using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Tables.SitIn;

/// <summary>Opt in to being dealt into hands from the next one.</summary>
public sealed record SitInCommand(ActorContext Actor, Guid TableId) : ICommand;
