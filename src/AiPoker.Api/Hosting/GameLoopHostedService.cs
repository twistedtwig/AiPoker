using AiPoker.Application.Common;
using AiPoker.Application.Tables.ApplyTimeout;
using AiPoker.Application.Tables.FindDueTableWork;
using AiPoker.Application.Tables.StartNextHand;

namespace AiPoker.Api.Hosting;

/// <summary>
/// Drives time-based play: starts hands whose start time has come and applies timeouts. Every action it takes is an
/// ordinary command (actor = System), so it is validated and logged like player actions. All state is in the
/// database, so after a restart it simply carries on.
/// </summary>
public sealed class GameLoopHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<GameLoopHostedService> _logger;
    private readonly TimeSpan _interval;

    public GameLoopHostedService(IServiceScopeFactory scopeFactory, TimeProvider timeProvider, IConfiguration configuration, ILogger<GameLoopHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _timeProvider = timeProvider;
        _logger = logger;
        _interval = TimeSpan.FromMilliseconds(configuration.GetValue("GameLoop:IntervalMilliseconds", 1000));
    }

    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        DueTableWork work;
        using (var scope = _scopeFactory.CreateScope())
        {
            var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
            var result = await dispatcher.QueryAsync<FindDueTableWorkQuery, DueTableWork>(new FindDueTableWorkQuery(_timeProvider.GetUtcNow()), cancellationToken);
            if (!result.Success)
            {
                return;
            }

            work = result.Result;
        }

        foreach (var tableId in work.TableIdsWithExpiredTurn)
        {
            await ExecuteInOwnScopeAsync(new ApplyTimeoutCommand(ActorContext.System, tableId), cancellationToken);
        }

        foreach (var tableId in work.TableIdsReadyToStartHand)
        {
            await ExecuteInOwnScopeAsync(new StartNextHandCommand(ActorContext.System, tableId), cancellationToken);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval, _timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogError(exception, "Game loop iteration failed.");
            }
        }
    }

    private async Task ExecuteInOwnScopeAsync<TCommand>(TCommand command, CancellationToken cancellationToken) where TCommand : class, HoH.Architecture.CQRS.Command.ICommand
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var dispatcher = scope.ServiceProvider.GetRequiredService<ICommandDispatcher>();
            await dispatcher.ExecuteAsync(command, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "{Command} failed.", typeof(TCommand).Name);
        }
    }
}
