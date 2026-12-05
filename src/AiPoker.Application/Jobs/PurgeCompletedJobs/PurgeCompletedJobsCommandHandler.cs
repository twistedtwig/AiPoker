using AiPoker.Application.Common;
using AiPoker.Domain.Jobs;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AiPoker.Application.Jobs.PurgeCompletedJobs;

public sealed class PurgeCompletedJobsCommandHandler : ICommandHandler<PurgeCompletedJobsCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly BackgroundJobOptions _options;

    public PurgeCompletedJobsCommandHandler(IAppDbContext dbContext, TimeProvider timeProvider, IOptions<BackgroundJobOptions> options)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
        _options = options.Value;
    }

    public async Task<ICommandResult> ExecuteAsync(PurgeCompletedJobsCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Only the system can purge jobs.");
        }

        var cutOff = _timeProvider.GetUtcNow().AddDays(-_options.KeepCompletedJobsDays);
        var deleted = await _dbContext.BackgroundJobs
            .Where(job => job.Status == BackgroundJobStatus.Succeeded || job.Status == BackgroundJobStatus.Failed || job.Status == BackgroundJobStatus.Cancelled)
            .Where(job => job.CompletedUtc < cutOff)
            .ExecuteDeleteAsync(cancellationToken);
        return new CommandResultWithValue<int>(deleted);
    }
}
