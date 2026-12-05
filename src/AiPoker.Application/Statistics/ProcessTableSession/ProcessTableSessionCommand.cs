using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Statistics.ProcessTableSession;

/// <summary>
/// System command, run by a job when a persona leaves a table: a session of more than the minimum number of hands that
/// ends with more chips than were bought in counts as winning a game and earns XP.
/// </summary>
public sealed record ProcessTableSessionCommand(ActorContext Actor, Guid SessionId) : ICommand;
