using AiPoker.Application.Common;
using AiPoker.Contracts;
using AiPoker.Domain.Jobs;
using AutoValidator.Impl;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AiPoker.Application.Jobs;

/// <summary>System command run at start-up: creates or updates a cron schedule.</summary>
public sealed record EnsureRecurringJobCommand(ActorContext Actor, string Name, string JobType, string CronExpression) : ICommand;

public sealed class EnsureRecurringJobCommandProfile : ClassValidationProfile
{
    public EnsureRecurringJobCommandProfile()
    {
        CreateMap<EnsureRecurringJobCommand>()
            .ForMember(command => command.Name, (name, validator) => validator.LengthBetween(name, 3, 100, null))
            .ForMember(command => command.JobType, (jobType, validator) => validator.LengthBetween(jobType, 3, 100, null))
            .ForMember(command => command.CronExpression, expression => IsValidCron(expression), "Not a valid cron expression.");
    }

    private static bool IsValidCron(string expression)
    {
        try
        {
            Cronos.CronExpression.Parse(expression);
            return true;
        }
        catch (Cronos.CronFormatException)
        {
            return false;
        }
    }
}

public sealed class EnsureRecurringJobCommandHandler : ICommandHandler<EnsureRecurringJobCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public EnsureRecurringJobCommandHandler(IAppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(EnsureRecurringJobCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Only the system can schedule recurring jobs.");
        }

        var now = _timeProvider.GetUtcNow();
        var nextRun = BackgroundJobRunner.FindNextOccurrence(command.CronExpression, now) ?? DateTimeOffset.MaxValue;
        var existing = await _dbContext.RecurringJobs.SingleOrDefaultAsync(recurring => recurring.Name == command.Name, cancellationToken);
        if (existing is null)
        {
            _dbContext.RecurringJobs.Add(new RecurringJob
            {
                Id = Guid.NewGuid(),
                Name = command.Name,
                JobType = command.JobType,
                CronExpression = command.CronExpression,
                IsEnabled = true,
                NextRunUtc = nextRun,
                Version = Guid.NewGuid(),
            });
        }
        else if (existing.CronExpression != command.CronExpression || existing.JobType != command.JobType)
        {
            existing.CronExpression = command.CronExpression;
            existing.JobType = command.JobType;
            existing.NextRunUtc = nextRun;
            existing.Version = Guid.NewGuid();
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Results.Success();
    }
}

/// <summary>System command: deletes finished jobs older than the configured number of days.</summary>
public sealed record PurgeCompletedJobsCommand(ActorContext Actor) : ICommand;

public sealed class PurgeCompletedJobsCommandHandler : ICommandHandler<PurgeCompletedJobsCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly BackgroundJobOptions _options;

    public PurgeCompletedJobsCommandHandler(IAppDbContext dbContext, TimeProvider timeProvider, IOptions<BackgroundJobOptions> options)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
        _options = options.Value;
    }

    public async Task<ICommandResult> ExecuteAsync(PurgeCompletedJobsCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Only the system can purge jobs.");
        }

        var cutOff = _timeProvider.GetUtcNow().AddDays(-_options.KeepCompletedJobsDays);
        var deleted = await _dbContext.BackgroundJobs
            .Where(job => job.Status == BackgroundJobStatus.Succeeded || job.Status == BackgroundJobStatus.Failed || job.Status == BackgroundJobStatus.Cancelled)
            .Where(job => job.CompletedUtc < cutOff)
            .ExecuteDeleteAsync(cancellationToken);
        return new CommandResultWithValue<int>(deleted);
    }
}

public sealed class PurgeCompletedJobsHandler : IBackgroundJobHandler
{
    private readonly ICommandDispatcher _dispatcher;

    public PurgeCompletedJobsHandler(ICommandDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public string JobType => BackgroundJobTypes.PurgeCompletedJobs;

    public Task<ICommandResult> RunAsync(Guid? parameter, CancellationToken cancellationToken)
    {
        return _dispatcher.ExecuteAsync(new PurgeCompletedJobsCommand(ActorContext.System), cancellationToken);
    }
}

/// <summary>A system administrator puts a failed or cancelled job back in the queue to run now.</summary>
public sealed record RetryBackgroundJobCommand(ActorContext Actor, Guid JobId) : ICommand, ISystemAdminCommand;

public sealed class RetryBackgroundJobCommandHandler : ICommandHandler<RetryBackgroundJobCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public RetryBackgroundJobCommandHandler(IAppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(RetryBackgroundJobCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystemAdmin)
        {
            return Results.Failure(FailureKind.Forbidden, "Only system administrators can retry jobs.");
        }

        var job = await _dbContext.BackgroundJobs.SingleOrDefaultAsync(existing => existing.Id == command.JobId, cancellationToken);
        if (job is null)
        {
            return Results.Failure(FailureKind.NotFound, "Job not found.");
        }

        if (job.Status is not (BackgroundJobStatus.Failed or BackgroundJobStatus.Cancelled))
        {
            return Results.Failure(FailureKind.Conflict, "Only failed or cancelled jobs can be retried.");
        }

        job.Status = BackgroundJobStatus.Scheduled;
        job.RunAtUtc = _timeProvider.GetUtcNow();
        job.Attempts = 0;
        job.CompletedUtc = null;
        job.Version = Guid.NewGuid();
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Results.Success();
    }
}

/// <summary>A system administrator cancels a job that has not started yet.</summary>
public sealed record CancelBackgroundJobCommand(ActorContext Actor, Guid JobId) : ICommand, ISystemAdminCommand;

public sealed class CancelBackgroundJobCommandHandler : ICommandHandler<CancelBackgroundJobCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public CancelBackgroundJobCommandHandler(IAppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(CancelBackgroundJobCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystemAdmin)
        {
            return Results.Failure(FailureKind.Forbidden, "Only system administrators can cancel jobs.");
        }

        var job = await _dbContext.BackgroundJobs.SingleOrDefaultAsync(existing => existing.Id == command.JobId, cancellationToken);
        if (job is null)
        {
            return Results.Failure(FailureKind.NotFound, "Job not found.");
        }

        if (job.Status != BackgroundJobStatus.Scheduled)
        {
            return Results.Failure(FailureKind.Conflict, "Only jobs that are waiting to run can be cancelled.");
        }

        job.Status = BackgroundJobStatus.Cancelled;
        job.DeduplicationKey = null;
        job.CompletedUtc = _timeProvider.GetUtcNow();
        job.Version = Guid.NewGuid();
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Results.Success();
    }
}

/// <summary>Jobs for the admin area, newest activity first. Waiting jobs are ordered by when they will run.</summary>
public sealed record FindBackgroundJobsQuery(ActorContext Actor, BackgroundJobStatus? Status, string? JobType, int Page = 1, int PageSize = 50) : IQuery;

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

public sealed record GetBackgroundJobOverviewQuery(ActorContext Actor) : IQuery;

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
