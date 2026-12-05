using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Query;

namespace AiPoker.Application.Jobs.GetBackgroundJobOverview;

public sealed record GetBackgroundJobOverviewQuery(ActorContext Actor) : IQuery;
