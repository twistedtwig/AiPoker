using Microsoft.AspNetCore.Components.Authorization;

namespace AiPoker.Web.Authentication;

/// <summary>
/// Scoped (one per circuit). It never touches HttpContext: it finds the token session through the circuit's
/// <see cref="AuthenticationStateProvider"/> and asks <see cref="UserTokenService"/> for a fresh token.
/// </summary>
public sealed class SessionAccessTokenProvider : IAccessTokenProvider
{
    private readonly AuthenticationStateProvider _authenticationStateProvider;
    private readonly UserTokenService _tokenService;

    public SessionAccessTokenProvider(AuthenticationStateProvider authenticationStateProvider, UserTokenService tokenService)
    {
        _authenticationStateProvider = authenticationStateProvider;
        _tokenService = tokenService;
    }

    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        var state = await _authenticationStateProvider.GetAuthenticationStateAsync();
        var sessionKey = state.User.FindFirst(WebClaimTypes.TokenSession)?.Value;
        return sessionKey is null ? null : await _tokenService.GetAccessTokenAsync(sessionKey, cancellationToken);
    }
}
