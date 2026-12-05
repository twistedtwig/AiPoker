using AiPoker.Application.Common;
using AiPoker.Contracts.Accounts;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Accounts.GetAccount;

public sealed class GetAccountQueryHandler : IQueryHandler<GetAccountQuery, AccountDto>
{
    private readonly IAppDbContext _dbContext;
    private readonly IIdentityService _identityService;

    public GetAccountQueryHandler(IAppDbContext dbContext, IIdentityService identityService)
    {
        _dbContext = dbContext;
        _identityService = identityService;
    }

    public async Task<IQueryResult<AccountDto>> ExecuteAsync(GetAccountQuery query, CancellationToken cancellationToken)
    {
        var account = await _dbContext.Accounts
            .AsNoTracking()
            .Include(existing => existing.Personas)
            .SingleOrDefaultAsync(existing => existing.Id == query.Actor.AccountId, cancellationToken);
        if (account is null)
        {
            return Results.QueryFailure<AccountDto>(FailureKind.NotFound, "Account not found.");
        }

        var email = await _identityService.GetEmailAsync(account.Id, cancellationToken) ?? string.Empty;
        var personas = account.Personas
            .OrderBy(persona => persona.Type)
            .ThenBy(persona => persona.Name)
            .Select(persona => new PersonaDto(persona.Id, persona.Name, persona.Type.ToString(), persona.IsActive, persona.CreatedUtc, persona.Level))
            .ToList();

        return Results.Found(new AccountDto(account.Id, email, account.DisplayName, account.CurrentCredits, account.TotalCreditsObtained, personas));
    }
}
