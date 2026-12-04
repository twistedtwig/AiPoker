using System.Diagnostics;
using AiPoker.Infrastructure.Identity;
using HoH.Architecture.CQRS.Context;

namespace AiPoker.Api.Hosting;

/// <summary>Adds who ran each command/query (from the token) and a correlation id to the command log.</summary>
public sealed class HttpCommandQueryContextProvider : ICommandQueryContextProvider
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCommandQueryContextProvider(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public CommandQueryContext GetContext()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        var user = httpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return new CommandQueryContext
            {
                ActorType = httpContext is null ? "System" : "Anonymous",
                CorrelationId = Activity.Current?.TraceId.ToString() ?? httpContext?.TraceIdentifier,
            };
        }

        return new CommandQueryContext
        {
            ActorId = user.FindFirst(AiPokerClaims.PersonaId)?.Value,
            ActorType = user.FindFirst(AiPokerClaims.ActorType)?.Value,
            AccountId = user.FindFirst(AiPokerClaims.AccountId)?.Value,
            CorrelationId = Activity.Current?.TraceId.ToString() ?? httpContext!.TraceIdentifier,
        };
    }
}
