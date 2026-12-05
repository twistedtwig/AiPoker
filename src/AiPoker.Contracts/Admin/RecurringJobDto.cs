namespace AiPoker.Contracts.Admin;

public sealed record RecurringJobDto(
    Guid RecurringJobId,
    string Name,
    string JobType,
    string CronExpression,
    bool IsEnabled,
    DateTimeOffset NextRunUtc,
    DateTimeOffset? LastRunUtc,
    Guid? LastJobId);
