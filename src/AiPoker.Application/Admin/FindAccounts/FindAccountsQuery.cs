using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Query;

namespace AiPoker.Application.Admin.FindAccounts;

/// <summary>Accounts for the admin area, newest first, optionally filtered by name or email.</summary>
public sealed record FindAccountsQuery(ActorContext Actor, string? Search, int Page = 1, int PageSize = 50) : IQuery;
