namespace AiPoker.Contracts.Admin;

/// <summary>Counts of jobs by status, shown at the top of the admin jobs page.</summary>
public sealed record BackgroundJobOverviewDto(int Scheduled, int Running, int Succeeded, int Failed, int Cancelled, IReadOnlyList<RecurringJobDto> RecurringJobs);
