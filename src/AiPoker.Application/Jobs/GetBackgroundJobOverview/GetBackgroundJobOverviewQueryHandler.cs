using AiPoker.Application.Common;
using AiPoker.Contracts.Admin;
using AiPoker.Domain.Jobs;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Jobs.GetBackgroundJobOverview;

public sealed class GetBackgroundJobOverviewQueryHandler : IQueryHandler<GetBackgroundJobOverviewQuery, BackgroundJobOverviewDto>
{
    private readonly IAppDbContext _dbContext;

    public GetBackgroundJobOverviewQueryHandler(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IQueryResult<BackgroundJobOverviewDto>> ExecuteAsync(GetBackgroundJobOverviewQuery query, CancellationToken cancellationToken)
    {
        if (!query.Actor.IsSystemAdmin)
        {
            return Results.QueryFailure<BackgroundJobOverviewDto>(FailureKind.Forbidden, "Only system administrators can see jobs.");
        }

        var counts = await _dbContext.BackgroundJobs
            .AsNoTracking()
            .GroupBy(job => job.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Status, group => group.Count, cancellationToken);
        var recurring = await _dbContext.RecurringJobs
            .AsNoTracking()
            .OrderBy(job => job.Name)
            .Select(job => new RecurringJobDto(job.Id, job.Name, job.JobType, job.CronExpression, job.IsEnabled, job.NextRunUtc, job.LastRunUtc, job.LastJobId))
            .ToListAsync(cancellationToken);

        return Results.Found(new BackgroundJobOverviewDto(
            counts.GetValueOrDefault(BackgroundJobStatus.Scheduled),
            counts.GetValueOrDefault(BackgroundJobStatus.Running),
            counts.GetValueOrDefault(BackgroundJobStatus.Succeeded),
            counts.GetValueOrDefault(BackgroundJobStatus.Failed),
            counts.GetValueOrDefault(BackgroundJobStatus.Cancelled),
            recurring));
    }
}
