namespace AiPoker.Contracts;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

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

public sealed record RecurringJobDto(
    Guid RecurringJobId,
    string Name,
    string JobType,
    string CronExpression,
    bool IsEnabled,
    DateTimeOffset NextRunUtc,
    DateTimeOffset? LastRunUtc,
    Guid? LastJobId);

/// <summary>Counts of jobs by status, shown at the top of the admin jobs page.</summary>
public sealed record BackgroundJobOverviewDto(int Scheduled, int Running, int Succeeded, int Failed, int Cancelled, IReadOnlyList<RecurringJobDto> RecurringJobs);

public sealed record AccountAdminSummaryDto(
    Guid AccountId,
    string Email,
    string DisplayName,
    DateTimeOffset CreatedUtc,
    bool IsDisabled,
    bool IsSystemAdmin,
    long CurrentCredits,
    int PersonaCount);

public sealed record PersonaAdminDto(Guid PersonaId, string Name, string Type, bool IsActive, int Level, decimal CurrentXp, decimal AllTimeXp, DateTimeOffset CreatedUtc);

public sealed record SeatAdminDto(Guid TableId, string TableName, int SeatNumber, Guid PersonaId, long Stack, string Status);

public sealed record CreditTransactionDto(Guid TransactionId, string Type, long Amount, long BalanceAfter, Guid? TableId, DateTimeOffset CreatedUtc);

public sealed record AccountAdminDetailDto(
    Guid AccountId,
    string Email,
    string DisplayName,
    DateTimeOffset CreatedUtc,
    bool IsDisabled,
    DateTimeOffset? DisabledUtc,
    bool IsSystemAdmin,
    long CurrentCredits,
    long TotalCreditsObtained,
    IReadOnlyList<PersonaAdminDto> Personas,
    IReadOnlyList<SeatAdminDto> Seats,
    IReadOnlyList<CreditTransactionDto> RecentTransactions);
