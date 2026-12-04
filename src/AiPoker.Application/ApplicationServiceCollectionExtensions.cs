using AiPoker.Application.Common;
using AiPoker.Application.Tables;
using AiPoker.Games.Abstractions;
using HoH.Architecture.scaffolding.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AiPoker.Application;

public static class ApplicationServiceCollectionExtensions
{
    /// <summary>Registers command/query handlers, validators and application services. Hosts add hoh logging and infrastructure.</summary>
    public static IServiceCollection AddAiPokerApplication(this IServiceCollection services)
    {
        var assembly = typeof(ApplicationServiceCollectionExtensions).Assembly;
        services.RegisterCommandHandlers(ServiceLifetime.Scoped, assembly);
        services.RegisterQueryHandlers(ServiceLifetime.Scoped, assembly);
        services.AddAutoValidator(assembly);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ITableLockProvider, InProcessTableLockProvider>();
        services.TryAddSingleton<IGameEngineRegistry, GameEngineRegistry>();
        services.AddScoped<ICommandDispatcher, CommandDispatcher>();
        services.AddScoped<TableWorkflow>();
        return services;
    }
}
