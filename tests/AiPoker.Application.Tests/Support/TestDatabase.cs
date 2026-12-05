using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using AiPoker.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace AiPoker.Application.Tests.Support;

/// <summary>
/// A real <see cref="AppDbContext"/> on a temporary SQLite file, with a fake clock and a small service provider so code
/// that creates its own scopes (the job runner) can be tested.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"aipoker-application-{Guid.NewGuid():N}.db");
    private ServiceProvider? _services;

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));

    public BackgroundJobOptions JobOptions { get; } = new() { RetryDelaySeconds = 10, MaximumAttempts = 3, LeaseSeconds = 60 };

    public IServiceProvider Services => _services ?? throw new InvalidOperationException("Call InitialiseAsync first.");

    public static async Task<TestDatabase> CreateAsync(Action<IServiceCollection>? configure = null)
    {
        var database = new TestDatabase();
        await database.InitialiseAsync(configure);
        return database;
    }

    public async Task InitialiseAsync(Action<IServiceCollection>? configure)
    {
        var connectionString = new SqliteConnectionStringBuilder { DataSource = _path, DefaultTimeout = 30, Pooling = false }.ToString();
        var services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString).UseOpenIddict<Guid>());
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton(Options.Create(JobOptions));
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddScoped<IBackgroundJobScheduler, BackgroundJobScheduler>();
        services.AddSingleton<BackgroundJobRunner>();
        configure?.Invoke(services);
        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
    }

    /// <summary>A new context, like a new request would get.</summary>
    public AppDbContext CreateContext()
    {
        return Services.CreateScope().ServiceProvider.GetRequiredService<AppDbContext>();
    }

    public BackgroundJobScheduler CreateScheduler(IAppDbContext dbContext)
    {
        return new BackgroundJobScheduler(dbContext, Clock, Options.Create(JobOptions));
    }

    public async ValueTask DisposeAsync()
    {
        if (_services is not null)
        {
            await _services.DisposeAsync();
        }

        SqliteConnection.ClearAllPools();
        File.Delete(_path);
    }
}
