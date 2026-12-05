using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Jobs.PurgeCompletedJobs;

/// <summary>System command: deletes finished jobs older than the configured number of days.</summary>
public sealed record PurgeCompletedJobsCommand(ActorContext Actor) : ICommand;
