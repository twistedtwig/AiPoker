using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Jobs.RetryBackgroundJob;

/// <summary>A system administrator puts a failed or cancelled job back in the queue to run now.</summary>
public sealed record RetryBackgroundJobCommand(ActorContext Actor, Guid JobId) : ICommand, ISystemAdminCommand;
