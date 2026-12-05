using System.Collections.Concurrent;

namespace AiPoker.Web.Authentication;

/// <summary>
/// Hands out a valid access token for a sign-in session, refreshing it with the refresh token shortly before it
/// expires. The newest tokens are kept in <see cref="ITokenSessionStore"/> rather
/// than in the (read-only from a circuit) authentication cookie. The API does not rotate refresh tokens, so if the
/// store loses a session (a restart or eviction) the refresh token saved in the cookie still works.
/// </summary>
public sealed class UserTokenService
{
    private readonly ITokenSessionStore _store;
    private readonly ITokenRefreshClient _refreshClient;
    private readonly TimeProvider _timeProvider;
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _refreshLocks = new();

    public UserTokenService(ITokenSessionStore store, ITokenRefreshClient refreshClient, TimeProvider timeProvider)
    {
        _store = store;
        _refreshClient = refreshClient;
        _timeProvider = timeProvider;
    }

    /// <summary>Stores the tokens captured from the sign-in cookie unless the session already has (newer) tokens.</summary>
    public async Task<TokenSet> CaptureAsync(string sessionKey, TokenSet cookieTokens, CancellationToken cancellationToken)
    {
        var existing = await _store.GetAsync(sessionKey, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        await _store.SetAsync(sessionKey, cookieTokens, cancellationToken);
        return cookieTokens;
    }

    public async Task<string?> GetAccessTokenAsync(string sessionKey, CancellationToken cancellationToken)
    {
        var tokens = await _store.GetAsync(sessionKey, cancellationToken);
        if (tokens is null || tokens.RequiresSignIn)
        {
            return null;
        }

        if (!tokens.IsExpiringSoon(_timeProvider.GetUtcNow()))
        {
            return tokens.AccessToken;
        }

        var refreshLock = _refreshLocks.GetOrAdd(sessionKey, _ => new SemaphoreSlim(1, 1));
        await refreshLock.WaitAsync(cancellationToken);
        try
        {
            tokens = await _store.GetAsync(sessionKey, cancellationToken);
            if (tokens is null || tokens.RequiresSignIn)
            {
                return null;
            }

            if (!tokens.IsExpiringSoon(_timeProvider.GetUtcNow()))
            {
                return tokens.AccessToken;
            }

            var refreshed = tokens.RefreshToken is null ? null : await _refreshClient.RefreshAsync(tokens.RefreshToken, cancellationToken);
            if (refreshed is null)
            {
                await _store.SetAsync(sessionKey, TokenSet.SignInRequired(), cancellationToken);
                return null;
            }

            await _store.SetAsync(sessionKey, refreshed, cancellationToken);
            return refreshed.AccessToken;
        }
        finally
        {
            refreshLock.Release();
        }
    }

    /// <summary>
    /// Signing out: revokes the session's refresh token at the API so it is useless even if it leaked, then forgets
    /// the session. Falls back to the cookie's refresh token when the store has lost the session.
    /// </summary>
    public async Task SignOutAsync(string sessionKey, string? cookieRefreshToken, CancellationToken cancellationToken)
    {
        var tokens = await _store.GetAsync(sessionKey, cancellationToken);
        var refreshToken = tokens is { RequiresSignIn: false } ? tokens.RefreshToken ?? cookieRefreshToken : cookieRefreshToken;
        if (refreshToken is not null)
        {
            await _refreshClient.RevokeRefreshTokenAsync(refreshToken, cancellationToken);
        }

        await EndSessionAsync(sessionKey, cancellationToken);
    }

    public async Task EndSessionAsync(string sessionKey, CancellationToken cancellationToken)
    {
        await _store.RemoveAsync(sessionKey, cancellationToken);
        _refreshLocks.TryRemove(sessionKey, out _);
    }
}
