namespace AiPoker.Domain.Jobs;

public enum BackgroundJobKind
{
    /// <summary>Runs as soon as possible; every request creates a job.</summary>
    Immediate = 0,

    /// <summary>Runs after a delay; a second request while one is scheduled does nothing.</summary>
    Delayed = 1,

    /// <summary>Runs once requests stop for the backoff period; each request pushes the run time out, up to an optional cap.</summary>
    Debounced = 2,

    /// <summary>Created by a recurring (cron) schedule.</summary>
    Recurring = 3,
}

public enum BackgroundJobStatus
{
    Scheduled = 0,
    Running = 1,
    Succeeded = 2,
    Failed = 3,
    Cancelled = 4,
}

public class BackgroundJob
{
    /// <summary>Stored in <see cref="ParameterKey"/> for jobs without a parameter, so de-duplication still works.</summary>
    public const string NoParameterKey = "-";

    public Guid Id { get; set; }

    public string JobType { get; set; } = string.Empty;

    /// <summary>Identifies the job's subject (usually an entity id). Jobs with different keys are different jobs.</summary>
    public string ParameterKey { get; set; } = NoParameterKey;

    public string? ParameterJson { get; set; }

    public BackgroundJobKind Kind { get; set; }

    public BackgroundJobStatus Status { get; set; }

    /// <summary>
    /// "JobType|ParameterKey" while a delayed, debounced or recurring job is waiting to run, otherwise null. A unique index
    /// on it stops two servers scheduling the same job twice. Immediate jobs never set it, so they are never merged.
    /// </summary>
    public string? DeduplicationKey { get; set; }

    public DateTimeOffset CreatedUtc { get; set; }

    public DateTimeOffset RunAtUtc { get; set; }

    /// <summary>For debounced jobs: the latest time the job may be pushed back to.</summary>
    public DateTimeOffset? LatestRunAtUtc { get; set; }

    public int BackoffSeconds { get; set; }

    public int RequestCount { get; set; }

    public int Attempts { get; set; }

    public int MaximumAttempts { get; set; }

    public string? LockedBy { get; set; }

    public DateTimeOffset? LockedUntilUtc { get; set; }

    public DateTimeOffset? StartedUtc { get; set; }

    public DateTimeOffset? CompletedUtc { get; set; }

    public string? Error { get; set; }

    public Guid? RecurringJobId { get; set; }

    public Guid Version { get; set; }
}
