using AiPoker.Application.Common;
using AiPoker.Domain;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Accounts;

internal static class AiPersonaOwnership
{
    public static async Task<Persona?> GetOwnedActiveAiPersonaAsync(IAppDbContext dbContext, ActorContext actor, Guid personaId, CancellationToken cancellationToken)
    {
        if (actor.ActorType != ActorType.Human)
        {
            return null;
        }

        return await dbContext.Personas.SingleOrDefaultAsync(
            persona => persona.Id == personaId && persona.AccountId == actor.AccountId && persona.Type == PersonaType.Ai && persona.IsActive,
            cancellationToken);
    }
}
