using AiPoker.Application.Common;
using AiPoker.Domain.Jobs;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Jobs.CancelBackgroundJob;

public sealed class CancelBackgroundJobCommandHandler : ICommandHandler<CancelBackgroundJobCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public CancelBackgroundJobCommandHandler(IAppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(CancelBackgroundJobCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystemAdmin)
        {
            return Results.Failure(FailureKind.Forbidden, "Only system administrators can cancel jobs.");
        }

        var job = await _dbContext.BackgroundJobs.SingleOrDefaultAsync(existing => existing.Id == command.JobId, cancellationToken);
        if (job is null)
        {
            return Results.Failure(FailureKind.NotFound, "Job not found.");
        }

        if (job.Status != BackgroundJobStatus.Scheduled)
        {
            return Results.Failure(FailureKind.Conflict, "Only jobs that are waiting to run can be cancelled.");
        }

        job.Status = BackgroundJobStatus.Cancelled;
        job.DeduplicationKey = null;
        job.CompletedUtc = _timeProvider.GetUtcNow();
        job.Version = Guid.NewGuid();
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Results.Success();
    }
}
