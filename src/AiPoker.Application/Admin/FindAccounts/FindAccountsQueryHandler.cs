using AiPoker.Application.Common;
using AiPoker.Contracts.Admin;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Admin.FindAccounts;

public sealed class FindAccountsQueryHandler : IQueryHandler<FindAccountsQuery, PagedResult<AccountAdminSummaryDto>>
{
    private readonly IAppDbContext _dbContext;
    private readonly IIdentityService _identityService;

    public FindAccountsQueryHandler(IAppDbContext dbContext, IIdentityService identityService)
    {
        _dbContext = dbContext;
        _identityService = identityService;
    }

    public async Task<IQueryResult<PagedResult<AccountAdminSummaryDto>>> ExecuteAsync(FindAccountsQuery query, CancellationToken cancellationToken)
    {
        if (!query.Actor.IsSystemAdmin)
        {
            return Results.QueryFailure<PagedResult<AccountAdminSummaryDto>>(FailureKind.Forbidden, "Only system administrators can list accounts.");
        }

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);
        var accounts = _dbContext.Accounts.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            var emailMatches = await _identityService.FindAccountIdsByEmailAsync(search, cancellationToken);
            accounts = accounts.Where(account => account.DisplayName.Contains(search) || emailMatches.Contains(account.Id));
        }

        var total = await accounts.CountAsync(cancellationToken);
        var rows = await accounts
            .OrderByDescending(account => account.CreatedUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(account => new
            {
                Account = account,
                PersonaCount = _dbContext.Personas.Count(persona => persona.AccountId == account.Id),
            })
            .ToListAsync(cancellationToken);
        var users = await _identityService.FindUsersAsync(rows.Select(row => row.Account.Id).ToList(), cancellationToken);

        var items = rows
            .Select(row =>
            {
                var user = users.GetValueOrDefault(row.Account.Id);
                return new AccountAdminSummaryDto(
                    row.Account.Id,
                    user?.Email ?? string.Empty,
                    row.Account.DisplayName,
                    row.Account.CreatedUtc,
                    row.Account.IsDisabled,
                    user?.IsSystemAdmin ?? false,
                    row.Account.CurrentCredits,
                    row.PersonaCount);
            })
            .ToList();

        return Results.Found(new PagedResult<AccountAdminSummaryDto>(items, page, pageSize, total));
    }
}
