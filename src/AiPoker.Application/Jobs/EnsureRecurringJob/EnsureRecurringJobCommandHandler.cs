using AiPoker.Application.Common;
using AiPoker.Domain.Jobs;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Jobs.EnsureRecurringJob;

public sealed class EnsureRecurringJobCommandHandler : ICommandHandler<EnsureRecurringJobCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public EnsureRecurringJobCommandHandler(IAppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(EnsureRecurringJobCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Only the system can schedule recurring jobs.");
        }

        var now = _timeProvider.GetUtcNow();
        var nextRun = BackgroundJobRunner.GetNextOccurrence(command.CronExpression, now) ?? DateTimeOffset.MaxValue;
        var existing = await _dbContext.RecurringJobs.SingleOrDefaultAsync(recurring => recurring.Name == command.Name, cancellationToken);
        if (existing is null)
        {
            _dbContext.RecurringJobs.Add(new RecurringJob
            {
                Id = Guid.NewGuid(),
                Name = command.Name,
                JobType = command.JobType,
                CronExpression = command.CronExpression,
                IsEnabled = true,
                NextRunUtc = nextRun,
                Version = Guid.NewGuid(),
            });
        }
        else if (existing.CronExpression != command.CronExpression || existing.JobType != command.JobType)
        {
            existing.CronExpression = command.CronExpression;
            existing.JobType = command.JobType;
            existing.NextRunUtc = nextRun;
            existing.Version = Guid.NewGuid();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Results.Success();
    }
}
