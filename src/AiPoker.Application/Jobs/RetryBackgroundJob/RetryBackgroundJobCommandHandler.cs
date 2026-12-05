using AiPoker.Application.Common;
using AiPoker.Domain.Jobs;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Jobs.RetryBackgroundJob;

public sealed class RetryBackgroundJobCommandHandler : ICommandHandler<RetryBackgroundJobCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public RetryBackgroundJobCommandHandler(IAppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(RetryBackgroundJobCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystemAdmin)
        {
            return Results.Failure(FailureKind.Forbidden, "Only system administrators can retry jobs.");
        }

        var job = await _dbContext.BackgroundJobs.SingleOrDefaultAsync(existing => existing.Id == command.JobId, cancellationToken);
        if (job is null)
        {
            return Results.Failure(FailureKind.NotFound, "Job not found.");
        }

        if (job.Status is not (BackgroundJobStatus.Failed or BackgroundJobStatus.Cancelled))
        {
            return Results.Failure(FailureKind.Conflict, "Only failed or cancelled jobs can be retried.");
        }

        job.Status = BackgroundJobStatus.Scheduled;
        job.RunAtUtc = _timeProvider.GetUtcNow();
        job.Attempts = 0;
        job.CompletedUtc = null;
        job.Version = Guid.NewGuid();
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Results.Success();
    }
}
