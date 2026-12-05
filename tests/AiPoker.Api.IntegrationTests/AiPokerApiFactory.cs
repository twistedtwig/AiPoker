using AiPoker.Api.Hosting;
using AiPoker.Infrastructure.Persistence;
using HoH.Architecture.CQRS.Logging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace AiPoker.Api.IntegrationTests;

/// <summary>Runs the real API in memory on SQLite, with a controllable clock and the game loop driven by tests.</summary>
public sealed class AiPokerApiFactory : WebApplicationFactory<Program>
{
    public const string WebBaseUrl = "https://web.test";
    public const string WebClientSecret = "integration-test-secret";
    public const string AdminEmail = "admin@aipoker.test";

    private readonly string _gameDatabasePath = Path.Combine(Path.GetTempPath(), $"aipoker-game-{Guid.NewGuid():N}.db");
    private readonly string _logDatabasePath = Path.Combine(Path.GetTempPath(), $"aipoker-log-{Guid.NewGuid():N}.db");


    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public async Task RunGameLoopAsync()
    {
        var loop = new GameLoopHostedService(
            Services.GetRequiredService<IServiceScopeFactory>(),
            Clock,
            Services.GetRequiredService<IConfiguration>(),
            NullLogger<GameLoopHostedService>.Instance);
        await loop.RunOnceAsync(CancellationToken.None);
    }

    /// <summary>Runs every background job that is due (now, by the fake clock) until none are left.</summary>
    public async Task<int> RunBackgroundJobsAsync()
    {
        return await Services.GetRequiredService<AiPoker.Application.Jobs.BackgroundJobRunner>().RunUntilIdleAsync("integration-tests", CancellationToken.None);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        var settings = new Dictionary<string, string>
        {
            ["ConnectionStrings:GameDb"] = "unused",
            ["ConnectionStrings:CommandLogDb"] = "unused",
            ["Auth:RequireHttps"] = "false",
            ["Auth:WebBaseUrl"] = WebBaseUrl,
            ["Auth:WebClientSecret"] = WebClientSecret,
            ["Auth:AdminEmails:0"] = AdminEmail,
            ["GameLoop:Enabled"] = "false",
            ["Jobs:Enabled"] = "false",
        };
        foreach (var setting in settings)
        {
            builder.UseSetting(setting.Key, setting.Value);
        }

        builder.ConfigureServices(services =>
        {
            ReplaceDbContext<AppDbContext>(services, options => options.UseSqlite(ConnectionString(_gameDatabasePath)).UseOpenIddict<Guid>());
            ReplaceDbContext<LoggingDbContext>(services, options => options.UseSqlite(ConnectionString(_logDatabasePath)));
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            SqliteConnection.ClearAllPools();
            File.Delete(_gameDatabasePath);
            File.Delete(_logDatabasePath);
        }
    }

    private static string ConnectionString(string path)
    {
        return new SqliteConnectionStringBuilder { DataSource = path, DefaultTimeout = 30, Pooling = false }.ToString();
    }

    private static void ReplaceDbContext<TContext>(IServiceCollection services, Action<DbContextOptionsBuilder> configure) where TContext : DbContext
    {
        services.RemoveAll<DbContextOptions<TContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<TContext>>();
        services.RemoveAll<TContext>();
        services.AddDbContext<TContext>(configure);
    }
}
