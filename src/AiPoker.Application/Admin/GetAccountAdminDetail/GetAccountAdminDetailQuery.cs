using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Query;

namespace AiPoker.Application.Admin.GetAccountAdminDetail;

public sealed record GetAccountAdminDetailQuery(ActorContext Actor, Guid AccountId) : IQuery;
