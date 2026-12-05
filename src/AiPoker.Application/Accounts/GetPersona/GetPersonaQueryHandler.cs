using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Accounts.GetPersona;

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
