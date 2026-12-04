using System.Security.Claims;
using AiPoker.Web.Api;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace AiPoker.Web.Authentication;

public static class AuthenticationServiceCollectionExtensions
{
    public static IServiceCollection AddAiPokerAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var apiOptions = configuration.GetSection(AiPokerApiOptions.SectionName).Get<AiPokerApiOptions>() ?? new AiPokerApiOptions();
        var authOptions = configuration.GetSection(WebAuthenticationOptions.SectionName).Get<WebAuthenticationOptions>() ?? new WebAuthenticationOptions();
        services.Configure<WebAuthenticationOptions>(configuration.GetSection(WebAuthenticationOptions.SectionName));

        services.AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
            })
            .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
            {
                options.Cookie.Name = "AiPoker.Web.Auth";
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.SlidingExpiration = true;
                options.Events.OnValidatePrincipal = TokenSessionCookieEvents.ValidatePrincipalAsync;
            })
            .AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, options =>
            {
                options.Authority = apiOptions.GetBaseUri().AbsoluteUri;
                options.RequireHttpsMetadata = authOptions.RequireHttpsMetadata;
                options.ClientId = authOptions.ClientId;
                options.ClientSecret = authOptions.ClientSecret;
                options.ResponseType = OpenIdConnectResponseType.Code;
                options.UsePkce = true;
                options.SaveTokens = true;
                options.GetClaimsFromUserInfoEndpoint = false;
                options.MapInboundClaims = false;
                options.Scope.Clear();
                foreach (var scope in new[] { "openid", "profile", "offline_access", "aipoker_api" })
                {
                    options.Scope.Add(scope);
                }

                options.TokenValidationParameters.NameClaimType = WebClaimTypes.Name;
                options.TokenValidationParameters.RoleClaimType = WebClaimTypes.Role;
                options.Events.OnTokenValidated = context =>
                {
                    if (context.Principal?.Identity is ClaimsIdentity identity)
                    {
                        identity.AddClaim(new Claim(WebClaimTypes.TokenSession, Guid.NewGuid().ToString("N")));
                    }

                    return Task.CompletedTask;
                };
            });

        services.AddAuthorization();
        services.AddCascadingAuthenticationState();
        services.AddDistributedMemoryCache();
        services.AddSingleton<ITokenSessionStore, DistributedTokenSessionStore>();
        services.AddHttpClient(TokenRefreshClient.HttpClientName, client => client.BaseAddress = apiOptions.GetBaseUri());
        services.AddSingleton<ITokenRefreshClient, TokenRefreshClient>();
        services.AddSingleton<UserTokenService>();
        services.AddScoped<IAccessTokenProvider, SessionAccessTokenProvider>();
        return services;
    }
}
