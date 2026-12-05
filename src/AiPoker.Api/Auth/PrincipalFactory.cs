using System.Security.Claims;
using AiPoker.Domain;
using AiPoker.Infrastructure.Identity;
using AiPoker.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AiPoker.Api.Auth;

/// <summary>Builds the identity placed in tokens. The subject is always the acting persona.</summary>
public sealed class PrincipalFactory
{
    private readonly AppDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public PrincipalFactory(AppDbContext dbContext, UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public async Task<ClaimsPrincipal?> CreateForHumanAsync(Guid accountId, IEnumerable<string> scopes, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(accountId.ToString());
        var persona = await _dbContext.Personas.SingleOrDefaultAsync(
            existing => existing.AccountId == accountId && existing.Type == PersonaType.Human && existing.IsActive,
            cancellationToken);
        var isDisabled = await _dbContext.Accounts.AnyAsync(account => account.Id == accountId && account.IsDisabled, cancellationToken);
        if (user is null || persona is null || isDisabled || await _userManager.IsLockedOutAsync(user))
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        return Create(persona, scopes, roles, user.Email);
    }

    public async Task<ClaimsPrincipal?> CreateForAiAsync(string? clientId, IEnumerable<string> scopes, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(clientId, out var personaId))
        {
            return null;
        }

        var persona = await _dbContext.Personas.SingleOrDefaultAsync(
            existing => existing.Id == personaId && existing.Type == PersonaType.Ai && existing.IsActive,
            cancellationToken);
        if (persona is null || await _dbContext.Accounts.AnyAsync(account => account.Id == persona.AccountId && account.IsDisabled, cancellationToken))
        {
            return null;
        }

        return Create(persona, scopes, [], null);
    }

    private static ClaimsPrincipal Create(Persona persona, IEnumerable<string> scopes, IEnumerable<string> roles, string? email)
    {
        var identity = new ClaimsIdentity(TokenValidationParameters.DefaultAuthenticationType, Claims.Name, Claims.Role);
        identity.SetClaim(Claims.Subject, persona.Id.ToString())
            .SetClaim(Claims.Name, persona.Name)
            .SetClaim(AiPokerClaims.AccountId, persona.AccountId.ToString())
            .SetClaim(AiPokerClaims.PersonaId, persona.Id.ToString())
            .SetClaim(AiPokerClaims.PersonaName, persona.Name)
            .SetClaim(AiPokerClaims.ActorType, persona.ActorType.ToString())
            .SetClaims(Claims.Role, [.. roles]);
        if (email is not null)
        {
            identity.SetClaim(Claims.Email, email);
        }

        identity.SetScopes(scopes);
        identity.SetDestinations(claim => claim.Type switch
        {
            Claims.Name or Claims.Subject or Claims.Email or Claims.Role or AiPokerClaims.PersonaName
                => [Destinations.AccessToken, Destinations.IdentityToken],
            _ => [Destinations.AccessToken],
        });

        return new ClaimsPrincipal(identity);
    }
}
