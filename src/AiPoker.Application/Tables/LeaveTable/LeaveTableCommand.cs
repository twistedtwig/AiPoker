using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Tables.LeaveTable;

/// <summary>Stop observing a table; standing up first if seated.</summary>
public sealed record LeaveTableCommand(ActorContext Actor, Guid TableId) : ICommand;
