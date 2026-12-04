using AiPoker.Infrastructure.Identity;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AiPoker.Api.Auth;

/// <summary>OpenIddict pass-through endpoints. Tokens are reference tokens stored server-side, so they can be revoked.</summary>
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class AuthorizationController : Controller
{
    private readonly PrincipalFactory _principalFactory;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AuthorizationController(PrincipalFactory principalFactory, SignInManager<ApplicationUser> signInManager)
    {
        _principalFactory = principalFactory;
        _signInManager = signInManager;
    }

    [HttpGet("~/connect/authorize")]
    [HttpPost("~/connect/authorize")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> AuthorizeAsync(CancellationToken cancellationToken)
    {
        var request = HttpContext.GetOpenIddictServerRequest() ?? throw new InvalidOperationException("Not an OpenID Connect request.");
        var cookie = await HttpContext.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        if (!cookie.Succeeded || request.HasPromptValue(PromptValues.Login))
        {
            var parameters = Request.HasFormContentType ? Request.Form.ToList() : Request.Query.ToList();
            var returnUrl = Request.PathBase + Request.Path + QueryString.Create(
                parameters.Where(parameter => parameter.Key != Parameters.Prompt));
            return Challenge(new AuthenticationProperties { RedirectUri = returnUrl }, IdentityConstants.ApplicationScheme);
        }

        var accountId = Guid.Parse(_signInManager.UserManager.GetUserId(cookie.Principal!)!);
        var principal = await _principalFactory.CreateForHumanAsync(accountId, request.GetScopes(), cancellationToken);
        if (principal is null)
        {
            return Forbid(ErrorProperties(Errors.AccessDenied, "The account is not available."), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        return SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    [HttpPost("~/connect/token")]
    [IgnoreAntiforgeryToken]
    [Produces("application/json")]
    public async Task<IActionResult> ExchangeAsync(CancellationToken cancellationToken)
    {
        var request = HttpContext.GetOpenIddictServerRequest() ?? throw new InvalidOperationException("Not an OpenID Connect request.");

        if (request.IsClientCredentialsGrantType())
        {
            var aiPrincipal = await _principalFactory.CreateForAiAsync(request.ClientId, request.GetScopes(), cancellationToken);
            return aiPrincipal is null
                ? Forbid(ErrorProperties(Errors.InvalidClient, "This AI persona is not active."), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme)
                : SignIn(aiPrincipal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        if (request.IsAuthorizationCodeGrantType() || request.IsRefreshTokenGrantType())
        {
            var stored = await HttpContext.AuthenticateAsync(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
            var accountClaim = stored.Principal?.GetClaim(AiPokerClaims.AccountId);
            var principal = Guid.TryParse(accountClaim, out var accountId)
                ? await _principalFactory.CreateForHumanAsync(accountId, stored.Principal!.GetScopes(), cancellationToken)
                : null;
            return principal is null
                ? Forbid(ErrorProperties(Errors.InvalidGrant, "The account is no longer available."), OpenIddictServerAspNetCoreDefaults.AuthenticationScheme)
                : SignIn(principal, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        }

        return BadRequest(new { error = Errors.UnsupportedGrantType });
    }

    [HttpGet("~/connect/endsession")]
    [HttpPost("~/connect/endsession")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> EndSessionAsync()
    {
        await _signInManager.SignOutAsync();
        return SignOut(new AuthenticationProperties { RedirectUri = "/" }, OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private static AuthenticationProperties ErrorProperties(string error, string description)
    {
        return new AuthenticationProperties(new Dictionary<string, string?>
        {
            [OpenIddictServerAspNetCoreConstants.Properties.Error] = error,
            [OpenIddictServerAspNetCoreConstants.Properties.ErrorDescription] = description,
        });
    }
}
