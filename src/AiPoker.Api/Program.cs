using System.Text.Json.Serialization;
using AiPoker.Api.Auth;
using AiPoker.Api.Hosting;
using AiPoker.Api.Realtime;
using AiPoker.Application;
using AiPoker.Contracts.Realtime;
using AiPoker.Infrastructure;
using AiPoker.Infrastructure.Identity;
using AiPoker.Infrastructure.Persistence;
using HoH.Architecture.CQRS.Logging;
using HoH.Architecture.scaffolding.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Validation.AspNetCore;
using Scalar.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;
var services = builder.Services;

services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(configuration.GetConnectionString("GameDb"));
    options.UseOpenIddict<Guid>();
});

services.AddHohArchitecture<EntityFrameworkCommandQueryLogger, LoggingDbContext>(options =>
{
    options.CommandQueryLoggingConnectionString = configuration.GetConnectionString("CommandLogDb") ?? string.Empty;
    options.UseServiceCollection = true;
    options.RunLoggingMigrationsOnStartup = false;
});
services.AddCommandQueryContextProvider<HttpCommandQueryContextProvider>();
services.AddHttpContextAccessor();

services.AddAiPokerApplication();
services.AddAiPokerInfrastructure();
services.AddScoped<PrincipalFactory>();
services.AddSingleton<DatabaseInitializer>();

services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = AiPoker.Contracts.Accounts.PasswordRules.MinimumLength;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireDigit = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.ClaimsIdentity.UserIdClaimType = Claims.Subject;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();
services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/account/login";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

var requireHttps = configuration.GetValue("Auth:RequireHttps", true);
services.AddOpenIddict()
    .AddCore(options => options.UseEntityFrameworkCore().UseDbContext<AppDbContext>().ReplaceDefaultEntities<Guid>())
    .AddServer(options =>
    {
        options.SetAuthorizationEndpointUris("connect/authorize")
            .SetTokenEndpointUris("connect/token")
            .SetEndSessionEndpointUris("connect/endsession")
            .SetRevocationEndpointUris("connect/revoke")
            .SetIntrospectionEndpointUris("connect/introspect");

        options.AllowAuthorizationCodeFlow()
            .RequireProofKeyForCodeExchange()
            .AllowRefreshTokenFlow()
            .AllowClientCredentialsFlow();

        options.RegisterScopes(Scopes.OpenId, Scopes.Email, Scopes.Profile, Scopes.Roles, Scopes.OfflineAccess, AiPokerClaims.ApiScope);
        options.UseReferenceAccessTokens().UseReferenceRefreshTokens();
        options.SetAccessTokenLifetime(TimeSpan.FromHours(1));

        // Refresh tokens are not rotated. The website keeps the newest tokens in a cache but can only fall back to the
        // ones saved in its sign-in cookie; with rotation, a lost cache would make it replay a redeemed token, which
        // OpenIddict treats as theft. They are reference tokens, revoked on sign-out, account disable and admin revoke.
        options.DisableRollingRefreshTokens();

        var certificateText = configuration["Auth:SigningCertificateBase64"];
        if (string.IsNullOrWhiteSpace(certificateText))
        {
            options.AddDevelopmentEncryptionCertificate().AddDevelopmentSigningCertificate();
        }
        else
        {
            var certificate = System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadPkcs12(
                Convert.FromBase64String(certificateText),
                configuration["Auth:SigningCertificatePassword"]);
            options.AddEncryptionCertificate(certificate).AddSigningCertificate(certificate);
        }

        var aspNetCore = options.UseAspNetCore()
            .EnableAuthorizationEndpointPassthrough()
            .EnableTokenEndpointPassthrough()
            .EnableEndSessionEndpointPassthrough()
            .EnableStatusCodePagesIntegration();
        if (!requireHttps)
        {
            aspNetCore.DisableTransportSecurityRequirement();
        }
    })
    .AddValidation(options =>
    {
        options.UseLocalServer();
        options.UseAspNetCore();
        options.EnableTokenEntryValidation();
    });

services.AddAuthentication(options =>
{
    options.DefaultScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
    options.DefaultAuthenticateScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
    options.DefaultForbidScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
});
services.AddAuthorization();

services.AddControllers().AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
services.AddRazorPages();
services.AddOpenApi();

var signalR = services.AddSignalR().AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
if (!string.IsNullOrWhiteSpace(configuration["Azure:SignalR:ConnectionString"]))
{
    signalR.AddAzureSignalR();
}

services.AddSingleton<IUserIdProvider, PersonaUserIdProvider>();
services.AddSingleton<TableSubscriptions>();
services.AddSingleton<AiPoker.Application.Common.ITableNotifier, SignalRTableNotifier>();
services.Configure<AiPoker.Application.Jobs.BackgroundJobOptions>(configuration.GetSection(AiPoker.Application.Jobs.BackgroundJobOptions.SectionName));
if (configuration.GetValue("Jobs:Enabled", true))
{
    services.AddHostedService<BackgroundJobHostedService>();
}

if (configuration.GetValue("GameLoop:Enabled", true))
{
    services.AddHostedService<GameLoopHostedService>();
}

var app = builder.Build();

await app.Services.GetRequiredService<DatabaseInitializer>().InitialiseAsync(CancellationToken.None);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

if (requireHttps)
{
    app.UseHttpsRedirection();
}

app.UseMiddleware<ConcurrencyConflictMiddleware>();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments(GameHubContract.HubPath)
        && context.Request.Query.TryGetValue("access_token", out var token)
        && !context.Request.Headers.ContainsKey("Authorization"))
    {
        context.Request.Headers.Authorization = $"Bearer {token}";
    }

    await next();
});
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => Results.Redirect(app.Environment.IsDevelopment() ? "/scalar" : "/api/v1/game-types")).ExcludeFromDescription();
app.MapControllers();
app.MapRazorPages();
app.MapHub<GameHub>(GameHubContract.HubPath);

app.Run();

public partial class Program;
