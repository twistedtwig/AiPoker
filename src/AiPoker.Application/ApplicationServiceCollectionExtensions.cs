using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using AiPoker.Application.Jobs.PurgeCompletedJobs;
using AiPoker.Application.Progression;
using AiPoker.Application.Progression.Badges;
using AiPoker.Application.Statistics;
using AiPoker.Application.Statistics.CalculateHandStatistics;
using AiPoker.Application.Statistics.ProcessTableSession;
using AiPoker.Application.Statistics.RebuildPersonaStatistics;
using AiPoker.Application.Statistics.RecalculateCurrentXp;
using AiPoker.Application.Statistics.RollUpPersonaStatistics;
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

        services.AddOptions<BackgroundJobOptions>();
        services.AddScoped<IBackgroundJobScheduler, BackgroundJobScheduler>();
        services.AddSingleton<BackgroundJobRunner>();
        services.AddScoped<IBackgroundJobHandler, CalculateHandStatisticsJobHandler>();
        services.AddScoped<IBackgroundJobHandler, RollUpPersonaStatisticsJobHandler>();
        services.AddScoped<IBackgroundJobHandler, RebuildPersonaStatisticsJobHandler>();
        services.AddScoped<IBackgroundJobHandler, ProcessTableSessionJobHandler>();
        services.AddScoped<IBackgroundJobHandler, RecalculateCurrentXpJobHandler>();
        services.AddScoped<IBackgroundJobHandler, PurgeCompletedJobsHandler>();

        services.AddScoped<XpService>();
        services.AddScoped<BadgeAwarder>();
        services.TryAddSingleton<IBadgeCatalog, CodeBadgeCatalog>();
        services.AddScoped<HandOutcomeStatistics>();
        services.AddScoped<IGameStatisticsModule, TexasHoldemStatisticsModule>();
        return services;
    }
}
