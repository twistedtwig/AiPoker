namespace AiPoker.Domain.Jobs;

public class BackgroundJob
{
    /// <summary>Stored in <see cref="ParameterKey"/> for jobs without a parameter, so de-duplication still works.</summary>
    public const string NoParameterKey = "-";

    /// <summary>Longest <see cref="Error"/> stored; longer messages are cut short.</summary>
    public const int MaximumErrorLength = 4000;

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
