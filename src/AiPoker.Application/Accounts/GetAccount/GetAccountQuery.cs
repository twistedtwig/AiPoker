using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Query;

namespace AiPoker.Application.Accounts.GetAccount;

public sealed record GetAccountQuery(ActorContext Actor) : IQuery;
