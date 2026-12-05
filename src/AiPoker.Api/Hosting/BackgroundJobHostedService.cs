using AiPoker.Application.Jobs;

namespace AiPoker.Api.Hosting;

/// <summary>
/// The background job worker. Every server runs one; they share the jobs table safely. After a pass that found work
/// it goes straight round again, otherwise it waits for the next tick.
/// </summary>
public sealed class BackgroundJobHostedService : BackgroundService
{
    private readonly BackgroundJobRunner _runner;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<BackgroundJobHostedService> _logger;
    private readonly TimeSpan _interval;
    private readonly string _workerId = $"{Environment.MachineName}:{Guid.NewGuid():N}";

    public BackgroundJobHostedService(BackgroundJobRunner runner, TimeProvider timeProvider, IConfiguration configuration, ILogger<BackgroundJobHostedService> logger)
    {
        _runner = runner;
        _timeProvider = timeProvider;
        _logger = logger;
        _interval = TimeSpan.FromMilliseconds(configuration.GetValue("Jobs:IntervalMilliseconds", 1000));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval, _timeProvider);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await _runner.RunUntilIdleAsync(_workerId, stoppingToken, maximumPasses: 10);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogError(exception, "Background job pass failed.");
            }
        }
    }
}
