using AiPoker.Application.Common;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;

namespace AiPoker.Infrastructure.Identity;

/// <summary>
/// Access tokens are reference tokens, so revoking the stored entry makes them stop working on the next request.
/// Token subjects are persona ids.
/// </summary>
public sealed class OpenIddictTokenRevocationService : ITokenRevocationService
{
    private readonly IOpenIddictTokenManager _tokenManager;
    private readonly IAppDbContext _dbContext;

    public OpenIddictTokenRevocationService(IOpenIddictTokenManager tokenManager, IAppDbContext dbContext)
    {
        _tokenManager = tokenManager;
        _dbContext = dbContext;
    }

    public async Task<int> RevokeForAccountAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var personaIds = await _dbContext.Personas
            .Where(persona => persona.AccountId == accountId)
            .Select(persona => persona.Id)
            .ToListAsync(cancellationToken);

        var revoked = 0;
        foreach (var personaId in personaIds)
        {
            revoked += await RevokeForPersonaAsync(personaId, cancellationToken);
        }

        return revoked;
    }

    public async Task<int> RevokeForPersonaAsync(Guid personaId, CancellationToken cancellationToken)
    {
        var revoked = 0;
        await foreach (var token in _tokenManager.FindBySubjectAsync(personaId.ToString(), cancellationToken))
        {
            if (await _tokenManager.TryRevokeAsync(token, cancellationToken))
            {
                revoked++;
            }
        }

        return revoked;
    }
}
