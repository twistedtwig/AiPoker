using AiPoker.Application.Common;
using AiPoker.Domain.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AiPoker.Application.Jobs;

public sealed class BackgroundJobScheduler : IBackgroundJobScheduler
{
    private readonly IAppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly BackgroundJobOptions _options;

    public BackgroundJobScheduler(IAppDbContext dbContext, TimeProvider timeProvider, IOptions<BackgroundJobOptions> options)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
        _options = options.Value;
    }

    public static string ToParameterKey(Guid? parameter)
    {
        return parameter?.ToString() ?? BackgroundJob.NoParameterKey;
    }

    public static string ToDeduplicationKey(string jobType, string parameterKey)
    {
        return $"{jobType}|{parameterKey}";
    }

    public Task EnqueueAsync(string jobType, Guid? parameter, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        _dbContext.BackgroundJobs.Add(CreateJob(jobType, parameter, BackgroundJobKind.Immediate, now, now, deduplicate: false));
        return Task.CompletedTask;
    }

    public async Task ScheduleDelayedAsync(string jobType, Guid? parameter, TimeSpan delay, CancellationToken cancellationToken)
    {
        var existing = await FindWaitingAsync(jobType, parameter, cancellationToken);
        if (existing is not null)
        {
            existing.RequestCount++;
            existing.Version = Guid.NewGuid();
            return;
        }

        var now = _timeProvider.GetUtcNow();
        var job = CreateJob(jobType, parameter, BackgroundJobKind.Delayed, now, now + delay, deduplicate: true);
        job.BackoffSeconds = (int)delay.TotalSeconds;
        _dbContext.BackgroundJobs.Add(job);
    }

    public async Task ScheduleDebouncedAsync(string jobType, Guid? parameter, TimeSpan backoff, TimeSpan? maximumDelay, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        var existing = await FindWaitingAsync(jobType, parameter, cancellationToken);
        if (existing is not null)
        {
            var pushedTo = now + backoff;
            if (existing.LatestRunAtUtc is not null && pushedTo > existing.LatestRunAtUtc)
            {
                pushedTo = existing.LatestRunAtUtc.Value;
            }

            if (pushedTo > existing.RunAtUtc)
            {
                existing.RunAtUtc = pushedTo;
            }

            existing.RequestCount++;
            existing.Version = Guid.NewGuid();
            return;
        }

        var job = CreateJob(jobType, parameter, BackgroundJobKind.Debounced, now, now + backoff, deduplicate: true);
        job.BackoffSeconds = (int)backoff.TotalSeconds;
        job.LatestRunAtUtc = maximumDelay is null ? null : now + maximumDelay.Value;
        if (job.LatestRunAtUtc is not null && job.RunAtUtc > job.LatestRunAtUtc)
        {
            job.RunAtUtc = job.LatestRunAtUtc.Value;
        }

        _dbContext.BackgroundJobs.Add(job);
    }

    internal BackgroundJob CreateJob(string jobType, Guid? parameter, BackgroundJobKind kind, DateTimeOffset now, DateTimeOffset runAt, bool deduplicate)
    {
        var parameterKey = ToParameterKey(parameter);
        return new BackgroundJob
        {
            Id = Guid.NewGuid(),
            JobType = jobType,
            ParameterKey = parameterKey,
            Kind = kind,
            Status = BackgroundJobStatus.Scheduled,
            DeduplicationKey = deduplicate ? ToDeduplicationKey(jobType, parameterKey) : null,
            CreatedUtc = now,
            RunAtUtc = runAt,
            RequestCount = 1,
            MaximumAttempts = _options.MaximumAttempts,
            Version = Guid.NewGuid(),
        };
    }

    private async Task<BackgroundJob?> FindWaitingAsync(string jobType, Guid? parameter, CancellationToken cancellationToken)
    {
        var key = ToDeduplicationKey(jobType, ToParameterKey(parameter));
        var local = _dbContext.BackgroundJobs.Local.FirstOrDefault(job => job.DeduplicationKey == key);
        if (local is not null)
        {
            return local;
        }

        return await _dbContext.BackgroundJobs.FirstOrDefaultAsync(job => job.DeduplicationKey == key, cancellationToken);
    }
}
