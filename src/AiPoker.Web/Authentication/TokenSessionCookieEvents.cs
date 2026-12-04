using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace AiPoker.Web.Authentication;

/// <summary>
/// Runs whenever the sign-in cookie is read, i.e. on the initial page request and on the request that opens the
/// Blazor circuit. It captures the tokens saved in the cookie into the token session store so circuits can use them.
/// </summary>
public static class TokenSessionCookieEvents
{
    public static async Task ValidatePrincipalAsync(CookieValidatePrincipalContext context)
    {
        var sessionKey = context.Principal?.FindFirst(WebClaimTypes.TokenSession)?.Value;
        var accessToken = context.Properties.GetTokenValue("access_token");
        if (sessionKey is null || accessToken is null)
        {
            await RejectAsync(context);
            return;
        }

        var tokenService = context.HttpContext.RequestServices.GetRequiredService<UserTokenService>();
        var cookieTokens = new TokenSet(accessToken, context.Properties.GetTokenValue("refresh_token"), ReadExpiry(context.Properties));
        var tokens = await tokenService.CaptureAsync(sessionKey, cookieTokens, context.HttpContext.RequestAborted);
        if (tokens.RequiresSignIn)
        {
            await tokenService.EndSessionAsync(sessionKey, context.HttpContext.RequestAborted);
            await RejectAsync(context);
        }
    }

    private static DateTimeOffset ReadExpiry(AuthenticationProperties properties)
    {
        var expiresAt = properties.GetTokenValue("expires_at");
        return DateTimeOffset.TryParse(expiresAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)
            ? parsed
            : DateTimeOffset.MinValue;
    }

    private static async Task RejectAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
