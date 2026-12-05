namespace AiPoker.Application.Jobs;

/// <summary>
/// Adds or changes jobs in the caller's unit of work: nothing is stored until the caller saves, so scheduling a job is
/// atomic with the change that needs it. A job's parameter is usually an entity id; jobs of the same type with different
/// parameters are separate jobs.
/// </summary>
public interface IBackgroundJobScheduler
{
    /// <summary>Runs as soon as a worker picks it up. Every call creates a new job.</summary>
    Task EnqueueAsync(string jobType, Guid? parameter, CancellationToken cancellationToken);

    /// <summary>Runs after <paramref name="delay"/>. If the same job is already waiting, nothing changes (its start is not pushed).</summary>
    Task ScheduleDelayedAsync(string jobType, Guid? parameter, TimeSpan delay, CancellationToken cancellationToken);

    /// <summary>
    /// Runs once no request has arrived for <paramref name="backoff"/>. Each request while the job waits pushes its start
    /// to now + backoff, but never past the first request + <paramref name="maximumDelay"/> when one is given.
    /// </summary>
    Task ScheduleDebouncedAsync(string jobType, Guid? parameter, TimeSpan backoff, TimeSpan? maximumDelay, CancellationToken cancellationToken);
}
