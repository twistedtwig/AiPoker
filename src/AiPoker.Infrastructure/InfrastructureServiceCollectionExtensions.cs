using AiPoker.Application.Common;
using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;
using AiPoker.Games.TexasHoldem;
using AiPoker.Infrastructure.Identity;
using AiPoker.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AiPoker.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>Game engines plus the services behind the application's identity, client and token interfaces.</summary>
    public static IServiceCollection AddAiPokerInfrastructure(this IServiceCollection services)
    {
        services.TryAddSingleton<IShuffler, CryptographicShuffler>();
        services.AddSingleton<ICardGameEngine>(serviceProvider => TexasHoldemGameEngine.CreateFixedLimit(serviceProvider.GetRequiredService<IShuffler>()));
        services.AddSingleton<ICardGameEngine>(serviceProvider => TexasHoldemGameEngine.CreateNoLimit(serviceProvider.GetRequiredService<IShuffler>()));

        services.AddScoped<IAppDbContext>(serviceProvider => serviceProvider.GetRequiredService<AppDbContext>());
        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IAiClientRegistry, OpenIddictAiClientRegistry>();
        services.AddScoped<ITokenRevocationService, OpenIddictTokenRevocationService>();
        return services;
    }
}
