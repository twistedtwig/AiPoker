using System.Security.Claims;
using AiPoker.Application.Common;
using AiPoker.Domain;
using AiPoker.Infrastructure.Identity;

namespace AiPoker.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The actor is always taken from the validated token, never from anything the client sends.</summary>
    public static ActorContext GetActor(this ClaimsPrincipal user)
    {
        var accountId = Guid.Parse(user.FindFirst(AiPokerClaims.AccountId)?.Value ?? throw new InvalidOperationException("Token has no account."));
        var personaId = Guid.Parse(user.FindFirst(AiPokerClaims.PersonaId)?.Value ?? throw new InvalidOperationException("Token has no persona."));
        var actorType = Enum.Parse<ActorType>(user.FindFirst(AiPokerClaims.ActorType)?.Value ?? throw new InvalidOperationException("Token has no actor type."));
        if (actorType == ActorType.System)
        {
            throw new InvalidOperationException("Tokens cannot act as the system.");
        }

        return new ActorContext(accountId, personaId, actorType, user.IsInRole(AiPokerClaims.SystemAdminRole));
    }
}
