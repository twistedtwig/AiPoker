using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using AiPoker.Application.Jobs.EnsureRecurringJob;
using AiPoker.Application.Tables.EnsureArea;
using AiPoker.Application.Tables.EnsureTable;
using AiPoker.Domain;
using AiPoker.Games.TexasHoldem;
using AiPoker.Infrastructure.Identity;
using AiPoker.Infrastructure.Persistence;
using HoH.Architecture.CQRS.Logging;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AiPoker.Api.Hosting;

/// <summary>
/// Runs once at start-up: brings both databases up to date, registers the website's OAuth client, makes configured
/// users admins and opens the starter table.
/// </summary>
public sealed class DatabaseInitializer
{
    public static readonly Guid DefaultTableId = Guid.Parse("8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0001");
    public const string DefaultTableName = "Texas holdem Limited";

    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(IServiceProvider serviceProvider, IConfiguration configuration, ILogger<DatabaseInitializer> logger)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task InitialiseAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        await PrepareDatabaseAsync(services.GetRequiredService<AppDbContext>(), cancellationToken);
        await PrepareDatabaseAsync(services.GetRequiredService<LoggingDbContext>(), cancellationToken);
        await EnsureWebClientAsync(services.GetRequiredService<IOpenIddictApplicationManager>(), cancellationToken);
        await EnsureScopesAsync(services.GetRequiredService<IOpenIddictScopeManager>(), cancellationToken);
        await EnsureAdminsAsync(services.GetRequiredService<RoleManager<IdentityRole<Guid>>>(), services.GetRequiredService<UserManager<ApplicationUser>>());
        var dispatcher = services.GetRequiredService<ICommandDispatcher>();
        await ExecuteSeedCommandAsync(
            dispatcher,
            new EnsureAreaCommand(ActorContext.System, Area.PublicAreaId, AreaType.Public, "Public", EarnsXp: true),
            cancellationToken);
        await EnsureDefaultTableAsync(dispatcher, cancellationToken);
        await ExecuteSeedCommandAsync(
            dispatcher,
            new EnsureRecurringJobCommand(ActorContext.System, "Nightly XP decay", BackgroundJobTypes.RecalculateCurrentXp, "5 0 * * *"),
            cancellationToken);
        await ExecuteSeedCommandAsync(
            dispatcher,
            new EnsureRecurringJobCommand(ActorContext.System, "Purge finished jobs", BackgroundJobTypes.PurgeCompletedJobs, "30 3 * * *"),
            cancellationToken);
    }

    private async Task ExecuteSeedCommandAsync<TCommand>(ICommandDispatcher dispatcher, TCommand command, CancellationToken cancellationToken)
        where TCommand : class, HoH.Architecture.CQRS.Command.ICommand
    {
        var result = await dispatcher.ExecuteAsync(command, cancellationToken);
        if (!result.Success)
        {
            _logger.LogError("Start-up command {Command} failed: {Messages}", typeof(TCommand).Name, string.Join(" ", result.Messages.Select(message => message.Text)));
        }
    }

    private static async Task PrepareDatabaseAsync(DbContext dbContext, CancellationToken cancellationToken)
    {
        if (dbContext.Database.IsSqlServer() && dbContext.Database.GetMigrations().Any())
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
            return;
        }

        await dbContext.Database.EnsureCreatedAsync(cancellationToken);
    }

    private async Task EnsureWebClientAsync(IOpenIddictApplicationManager applicationManager, CancellationToken cancellationToken)
    {
        var webBaseUrl = _configuration["Auth:WebBaseUrl"];
        var secret = _configuration["Auth:WebClientSecret"];
        if (string.IsNullOrWhiteSpace(webBaseUrl) || string.IsNullOrWhiteSpace(secret))
        {
            _logger.LogWarning("Auth:WebBaseUrl or Auth:WebClientSecret is not set, so the website cannot sign users in.");
            return;
        }

        var baseUri = webBaseUrl.TrimEnd('/');
        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = AiPokerClaims.WebClientId,
            ClientSecret = secret,
            ClientType = ClientTypes.Confidential,
            ConsentType = ConsentTypes.Implicit,
            DisplayName = "AI Poker website",
            RedirectUris = { new Uri($"{baseUri}/signin-oidc") },
            PostLogoutRedirectUris = { new Uri($"{baseUri}/signout-callback-oidc") },
            Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,
                Permissions.Endpoints.EndSession,
                Permissions.Endpoints.Revocation,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.GrantTypes.RefreshToken,
                Permissions.ResponseTypes.Code,
                Permissions.Scopes.Email,
                Permissions.Scopes.Profile,
                Permissions.Scopes.Roles,
                Permissions.Prefixes.Scope + AiPokerClaims.ApiScope,
            },
            Requirements = { Requirements.Features.ProofKeyForCodeExchange },
        };

        var existing = await applicationManager.FindByClientIdAsync(AiPokerClaims.WebClientId, cancellationToken);
        if (existing is null)
        {
            await applicationManager.CreateAsync(descriptor, cancellationToken);
            return;
        }

        await applicationManager.UpdateAsync(existing, descriptor, cancellationToken);
    }

    private static async Task EnsureScopesAsync(IOpenIddictScopeManager scopeManager, CancellationToken cancellationToken)
    {
        if (await scopeManager.FindByNameAsync(AiPokerClaims.ApiScope, cancellationToken) is null)
        {
            await scopeManager.CreateAsync(new OpenIddictScopeDescriptor { Name = AiPokerClaims.ApiScope, DisplayName = "AI Poker API" }, cancellationToken);
        }
    }

    private async Task EnsureAdminsAsync(RoleManager<IdentityRole<Guid>> roleManager, UserManager<ApplicationUser> userManager)
    {
        if (!await roleManager.RoleExistsAsync(AiPokerClaims.SystemAdminRole))
        {
            await roleManager.CreateAsync(new IdentityRole<Guid>(AiPokerClaims.SystemAdminRole));
        }

        foreach (var email in _configuration.GetSection("Auth:AdminEmails").Get<string[]>() ?? [])
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is not null && !await userManager.IsInRoleAsync(user, AiPokerClaims.SystemAdminRole))
            {
                await userManager.AddToRoleAsync(user, AiPokerClaims.SystemAdminRole);
            }
        }
    }

    private async Task EnsureDefaultTableAsync(ICommandDispatcher dispatcher, CancellationToken cancellationToken)
    {
        var result = await dispatcher.ExecuteAsync(
            new EnsureTableCommand(ActorContext.System, DefaultTableId, DefaultTableName, TexasHoldemGameTypes.FixedLimitId, 6, IsPublic: true, IsOpen: true, SettingsJson: null),
            cancellationToken);
        if (!result.Success)
        {
            _logger.LogError("Could not create the default table: {Messages}", string.Join(" ", result.Messages.Select(message => message.Text)));
        }
    }
}
