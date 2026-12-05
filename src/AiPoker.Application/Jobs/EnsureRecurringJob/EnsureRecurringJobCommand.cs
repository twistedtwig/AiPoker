using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Jobs.EnsureRecurringJob;

/// <summary>System command run at start-up: creates or updates a cron schedule.</summary>
public sealed record EnsureRecurringJobCommand(ActorContext Actor, string Name, string JobType, string CronExpression) : ICommand;
