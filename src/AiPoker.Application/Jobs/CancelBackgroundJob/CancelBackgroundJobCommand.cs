using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Jobs.CancelBackgroundJob;

/// <summary>A system administrator cancels a job that has not started yet.</summary>
public sealed record CancelBackgroundJobCommand(ActorContext Actor, Guid JobId) : ICommand, ISystemAdminCommand;
