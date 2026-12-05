namespace AiPoker.Application.Jobs;

/// <summary>Bound from the "Jobs" configuration section.</summary>
public sealed class BackgroundJobOptions
{
    public const string SectionName = "Jobs";

    /// <summary>How long a worker owns a job it has claimed before another worker may take it over.</summary>
    public int LeaseSeconds { get; set; } = 300;

    public int MaximumAttempts { get; set; } = 5;

    /// <summary>First retry delay; doubled on each further attempt.</summary>
    public int RetryDelaySeconds { get; set; } = 10;

    /// <summary>Jobs claimed per worker pass.</summary>
    public int BatchSize { get; set; } = 20;

    /// <summary>Finished jobs older than this are deleted by the purge job.</summary>
    public int KeepCompletedJobsDays { get; set; } = 14;

    /// <summary>Per-persona statistics roll-up: wait this long after the last hand.</summary>
    public int StatisticsBackoffSeconds { get; set; } = 300;

    /// <summary>Per-persona statistics roll-up: never later than this after the first waiting hand.</summary>
    public int StatisticsMaximumDelaySeconds { get; set; } = 1800;
}
