namespace AiPoker.Contracts.Admin;

public sealed record BackgroundJobDto(
    Guid JobId,
    string JobType,
    string ParameterKey,
    string Kind,
    string Status,
    DateTimeOffset CreatedUtc,
    DateTimeOffset RunAtUtc,
    DateTimeOffset? LatestRunAtUtc,
    int RequestCount,
    int Attempts,
    int MaximumAttempts,
    DateTimeOffset? StartedUtc,
    DateTimeOffset? CompletedUtc,
    string? LockedBy,
    string? Error);
