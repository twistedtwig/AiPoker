using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;

namespace AiPoker.Web.Authentication;

public static class AuthenticationEndpoints
{
    public const string LoginPath = "/authentication/login";
    public const string LogoutPath = "/authentication/logout";

    public static string BuildLoginUrl(string? returnUrl)
    {
        return $"{LoginPath}?returnUrl={Uri.EscapeDataString(ReturnUrls.MakeLocal(returnUrl))}";
    }

    public static IEndpointRouteBuilder MapAuthenticationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(LoginPath, (string? returnUrl) => TypedResults.Challenge(
                new AuthenticationProperties { RedirectUri = ReturnUrls.MakeLocal(returnUrl) },
                [OpenIdConnectDefaults.AuthenticationScheme]))
            .AllowAnonymous();

        endpoints.MapPost(LogoutPath, async ([FromForm] string? returnUrl, HttpContext context, UserTokenService tokenService) =>
            {
                var sessionKey = context.User.FindFirst(WebClaimTypes.TokenSession)?.Value;
                if (sessionKey is not null)
                {
                    var cookieRefreshToken = await context.GetTokenAsync(CookieAuthenticationDefaults.AuthenticationScheme, "refresh_token");
                    await tokenService.SignOutAsync(sessionKey, cookieRefreshToken, context.RequestAborted);
                }

                return TypedResults.SignOut(
                    new AuthenticationProperties { RedirectUri = ReturnUrls.MakeLocal(returnUrl) },
                    [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]);
            });

        return endpoints;
    }
}
