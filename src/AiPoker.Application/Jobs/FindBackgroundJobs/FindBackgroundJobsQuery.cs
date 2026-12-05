using AiPoker.Application.Common;
using AiPoker.Domain.Jobs;
using HoH.Architecture.CQRS.Query;

namespace AiPoker.Application.Jobs.FindBackgroundJobs;

/// <summary>Jobs for the admin area, newest activity first. Waiting jobs are ordered by when they will run.</summary>
public sealed record FindBackgroundJobsQuery(ActorContext Actor, BackgroundJobStatus? Status, string? JobType, int Page = 1, int PageSize = 50) : IQuery;
