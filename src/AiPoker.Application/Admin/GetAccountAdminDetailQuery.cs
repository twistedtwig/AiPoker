namespace AiPoker.Application.Admin;

using Common;
using HoH.Architecture.CQRS.Query;

public sealed record GetAccountAdminDetailQuery(ActorContext Actor, Guid AccountId) : IQuery;
