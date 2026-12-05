using AiPoker.Application.Common;
using AiPoker.Contracts;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Accounts;

public sealed record GetAccountQuery(ActorContext Actor) : IQuery;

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

        var email = await _identityService.FindEmailAsync(account.Id, cancellationToken) ?? string.Empty;
        var personas = account.Personas
            .OrderBy(persona => persona.Type)
            .ThenBy(persona => persona.Name)
            .Select(persona => new PersonaDto(persona.Id, persona.Name, persona.Type.ToString(), persona.IsActive, persona.CreatedUtc, persona.Level))
            .ToList();

        return Results.Found(new AccountDto(account.Id, email, account.DisplayName, account.CurrentCredits, account.TotalCreditsObtained, personas));
    }
}

public sealed record GetPersonaQuery(Guid PersonaId) : IQuery;

public sealed record PersonaSummary(Guid PersonaId, Guid AccountId, string Name, Domain.PersonaType Type, bool IsActive);

public sealed class GetPersonaQueryHandler : IQueryHandler<GetPersonaQuery, PersonaSummary>
{
    private readonly IAppDbContext _dbContext;

    public GetPersonaQueryHandler(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IQueryResult<PersonaSummary>> ExecuteAsync(GetPersonaQuery query, CancellationToken cancellationToken)
    {
        var persona = await _dbContext.Personas
            .AsNoTracking()
            .Where(existing => existing.Id == query.PersonaId)
            .Select(existing => new PersonaSummary(existing.Id, existing.AccountId, existing.Name, existing.Type, existing.IsActive))
            .SingleOrDefaultAsync(cancellationToken);

        return persona is null
            ? Results.QueryFailure<PersonaSummary>(FailureKind.NotFound, "Persona not found.")
            : Results.Found(persona);
    }
}
