using AiPoker.Application.Common;
using AiPoker.Domain.Jobs;
using Cronos;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiPoker.Application.Jobs;

/// <summary>
/// One pass of a worker: turns due cron schedules into jobs, claims due jobs and runs them. Claiming uses an optimistic
/// concurrency token, so any number of servers can run workers against the same database without running a job twice.
/// A job whose worker died is picked up again once its lease runs out.
/// </summary>
public sealed class BackgroundJobRunner
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly BackgroundJobOptions _options;
    private readonly ILogger<BackgroundJobRunner> _logger;

    public BackgroundJobRunner(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, IOptions<BackgroundJobOptions> options, ILogger<BackgroundJobRunner> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>Returns how many jobs were run.</summary>
    public async Task<int> RunDueJobsAsync(string workerId, CancellationToken cancellationToken)
    {
        await MaterialiseRecurringJobsAsync(cancellationToken);

        var jobIds = await FindDueJobIdsAsync(cancellationToken);
        var processed = 0;
        foreach (var jobId in jobIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var job = await ClaimAsync(jobId, workerId, cancellationToken);
            if (job is null)
            {
                continue;
            }

            var (success, error) = await ExecuteAsync(job, cancellationToken);
            await CompleteAsync(job, workerId, success, error, cancellationToken);
            processed++;
        }

        return processed;
    }

    /// <summary>Keeps running passes until nothing is due. Used by tests and by the hosted worker after a busy pass.</summary>
    public async Task<int> RunUntilIdleAsync(string workerId, CancellationToken cancellationToken, int maximumPasses = 100)
    {
        var total = 0;
        for (var pass = 0; pass < maximumPasses; pass++)
        {
            var processed = await RunDueJobsAsync(workerId, cancellationToken);
            total += processed;
            if (processed == 0)
            {
                break;
            }
        }

        return total;
    }

    public static DateTimeOffset? GetNextOccurrence(string cronExpression, DateTimeOffset after)
    {
        var next = CronExpression.Parse(cronExpression).GetNextOccurrence(after.UtcDateTime, TimeZoneInfo.Utc);
        return next is null ? null : new DateTimeOffset(next.Value, TimeSpan.Zero);
    }

    private async Task MaterialiseRecurringJobsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        var now = _timeProvider.GetUtcNow();
        var due = await dbContext.RecurringJobs
            .Where(recurring => recurring.IsEnabled && recurring.NextRunUtc <= now)
            .ToListAsync(cancellationToken);
        foreach (var recurring in due)
        {
            var deduplicationKey = BackgroundJobScheduler.ToDeduplicationKey(recurring.JobType, BackgroundJob.NoParameterKey);
            var alreadyWaiting = await dbContext.BackgroundJobs.AnyAsync(job => job.DeduplicationKey == deduplicationKey, cancellationToken);
            if (!alreadyWaiting)
            {
                var job = new BackgroundJob
                {
                    Id = Guid.NewGuid(),
                    JobType = recurring.JobType,
                    ParameterKey = BackgroundJob.NoParameterKey,
                    Kind = BackgroundJobKind.Recurring,
                    Status = BackgroundJobStatus.Scheduled,
                    DeduplicationKey = deduplicationKey,
                    CreatedUtc = now,
                    RunAtUtc = now,
                    RequestCount = 1,
                    MaximumAttempts = _options.MaximumAttempts,
                    RecurringJobId = recurring.Id,
                    Version = Guid.NewGuid(),
                };
                dbContext.BackgroundJobs.Add(job);
                recurring.LastJobId = job.Id;
            }

            recurring.LastRunUtc = now;
            recurring.NextRunUtc = GetNextOccurrence(recurring.CronExpression, now) ?? DateTimeOffset.MaxValue;
            recurring.Version = Guid.NewGuid();
        }

        if (due.Count == 0)
        {
            return;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another server materialised the same schedule first.
        }
    }

    private async Task<List<Guid>> FindDueJobIdsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        var now = _timeProvider.GetUtcNow();
        return await dbContext.BackgroundJobs
            .AsNoTracking()
            .Where(job => (job.Status == BackgroundJobStatus.Scheduled && job.RunAtUtc <= now)
                || (job.Status == BackgroundJobStatus.Running && job.LockedUntilUtc < now))
            .OrderBy(job => job.RunAtUtc)
            .Select(job => job.Id)
            .Take(_options.BatchSize)
            .ToListAsync(cancellationToken);
    }

    private async Task<BackgroundJob?> ClaimAsync(Guid jobId, string workerId, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        var now = _timeProvider.GetUtcNow();
        var job = await dbContext.BackgroundJobs.SingleOrDefaultAsync(existing => existing.Id == jobId, cancellationToken);
        var isDue = job is not null
            && ((job.Status == BackgroundJobStatus.Scheduled && job.RunAtUtc <= now)
                || (job.Status == BackgroundJobStatus.Running && job.LockedUntilUtc < now));
        if (job is null || !isDue)
        {
            return null;
        }

        job.Status = BackgroundJobStatus.Running;
        job.LockedBy = workerId;
        job.LockedUntilUtc = now.AddSeconds(_options.LeaseSeconds);
        job.StartedUtc = now;
        job.Attempts++;
        job.DeduplicationKey = null;
        job.Version = Guid.NewGuid();
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return job;
        }
        catch (DbUpdateConcurrencyException)
        {
            return null;
        }
    }

    private async Task<(bool Success, string? Error)> ExecuteAsync(BackgroundJob job, CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var handler = scope.ServiceProvider.GetServices<IBackgroundJobHandler>().FirstOrDefault(candidate => candidate.JobType == job.JobType);
            if (handler is null)
            {
                return (false, $"No handler is registered for job type '{job.JobType}'.");
            }

            Guid? parameter = Guid.TryParse(job.ParameterKey, out var parsed) ? parsed : null;
            var result = await handler.RunAsync(parameter, cancellationToken);
            return result.Success ? (true, null) : (false, DescribeFailure(result));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Background job {JobId} ({JobType}) failed.", job.Id, job.JobType);
            return (false, exception.Message);
        }
    }

    /// <summary>
    /// Records the outcome, but only while this worker still owns the claim. If the lease ran out and another worker
    /// re-claimed the job, that worker's run decides the outcome and this one is discarded.
    /// </summary>
    private async Task CompleteAsync(BackgroundJob claimed, string workerId, bool success, string? error, CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        var now = _timeProvider.GetUtcNow();
        var job = await dbContext.BackgroundJobs.SingleOrDefaultAsync(existing => existing.Id == claimed.Id, cancellationToken);
        if (job is null || job.Status != BackgroundJobStatus.Running || job.LockedBy != workerId || job.Version != claimed.Version)
        {
            _logger.LogWarning("Background job {JobId} ({JobType}) finished after its claim was lost; the result was discarded.", claimed.Id, claimed.JobType);
            return;
        }

        error = Truncate(error);
        job.LockedBy = null;
        job.LockedUntilUtc = null;
        job.Version = Guid.NewGuid();
        if (success)
        {
            job.Status = BackgroundJobStatus.Succeeded;
            job.CompletedUtc = now;
            job.Error = null;
        }
        else if (job.Attempts < job.MaximumAttempts)
        {
            job.Status = BackgroundJobStatus.Scheduled;
            job.RunAtUtc = now.AddSeconds(_options.RetryDelaySeconds * Math.Pow(2, job.Attempts - 1));
            job.Error = error;
        }
        else
        {
            job.Status = BackgroundJobStatus.Failed;
            job.CompletedUtc = now;
            job.Error = error;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Background job {JobId} ({JobType}) was re-claimed while finishing; the result was discarded.", claimed.Id, claimed.JobType);
        }
    }

    private static string? Truncate(string? error)
    {
        return error is null || error.Length <= BackgroundJob.MaximumErrorLength
            ? error
            : error[..(BackgroundJob.MaximumErrorLength - 1)] + "…";
    }

    private static string DescribeFailure(ICommandResult result)
    {
        var text = string.Join(" ", result.Messages.Select(message => message.Text).Where(message => !string.IsNullOrWhiteSpace(message)));
        return string.IsNullOrWhiteSpace(text) ? "The job's command failed." : text;
    }
}
