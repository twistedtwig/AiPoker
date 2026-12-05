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
