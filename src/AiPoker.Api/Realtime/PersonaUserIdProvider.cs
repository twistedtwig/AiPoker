using AiPoker.Infrastructure.Identity;
using Microsoft.AspNetCore.SignalR;

namespace AiPoker.Api.Realtime;

/// <summary>SignalR "users" are personas, so private events reach exactly the persona they belong to.</summary>
public sealed class PersonaUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
    {
        return connection.User?.FindFirst(AiPokerClaims.PersonaId)?.Value;
    }
}
