using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Tables.SitOut;

/// <summary>Skip the following hands but keep the seat. A hand already being played continues.</summary>
public sealed record SitOutCommand(ActorContext Actor, Guid TableId) : ICommand;
