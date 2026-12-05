using AiPoker.Application.Common;
using AiPoker.Contracts.Admin;
using AiPoker.Domain.Jobs;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Jobs.FindBackgroundJobs;

public sealed class FindBackgroundJobsQueryHandler : IQueryHandler<FindBackgroundJobsQuery, PagedResult<BackgroundJobDto>>
{
    private readonly IAppDbContext _dbContext;

    public FindBackgroundJobsQueryHandler(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IQueryResult<PagedResult<BackgroundJobDto>>> ExecuteAsync(FindBackgroundJobsQuery query, CancellationToken cancellationToken)
    {
        if (!query.Actor.IsSystemAdmin)
        {
            return Results.QueryFailure<PagedResult<BackgroundJobDto>>(FailureKind.Forbidden, "Only system administrators can see jobs.");
        }

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);
        var jobs = _dbContext.BackgroundJobs.AsNoTracking();
        if (query.Status is not null)
        {
            jobs = jobs.Where(job => job.Status == query.Status);
        }

        if (!string.IsNullOrWhiteSpace(query.JobType))
        {
            jobs = jobs.Where(job => job.JobType == query.JobType);
        }

        var ordered = query.Status is BackgroundJobStatus.Scheduled or BackgroundJobStatus.Running
            ? jobs.OrderBy(job => job.RunAtUtc)
            : jobs.OrderByDescending(job => job.CreatedUtc);
        var total = await jobs.CountAsync(cancellationToken);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Results.Found(new PagedResult<BackgroundJobDto>(items.Select(ToDto).ToList(), page, pageSize, total));
    }

    internal static BackgroundJobDto ToDto(BackgroundJob job)
    {
        return new BackgroundJobDto(
            job.Id,
            job.JobType,
            job.ParameterKey,
            job.Kind.ToString(),
            job.Status.ToString(),
            job.CreatedUtc,
            job.RunAtUtc,
            job.LatestRunAtUtc,
            job.RequestCount,
            job.Attempts,
            job.MaximumAttempts,
            job.StartedUtc,
            job.CompletedUtc,
            job.LockedBy,
            job.Error);
    }
}
