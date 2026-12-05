namespace AiPoker.Domain.Jobs;

/// <summary>A cron schedule that creates a <see cref="BackgroundJob"/> each time it is due.</summary>
public class RecurringJob
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string JobType { get; set; } = string.Empty;

    /// <summary>Standard five-field cron expression, evaluated in UTC.</summary>
    public string CronExpression { get; set; } = string.Empty;

    public bool IsEnabled { get; set; } = true;

    public DateTimeOffset NextRunUtc { get; set; }

    public DateTimeOffset? LastRunUtc { get; set; }

    public Guid? LastJobId { get; set; }

    public Guid Version { get; set; }
}
