namespace AiPoker.Web.Authentication;

/// <summary>Talks to the API's token endpoints on behalf of the website client.</summary>
public interface ITokenRefreshClient
{
    /// <summary>Redeems a refresh token at the API's token endpoint. Returns null when the API refuses it.</summary>
    Task<TokenSet?> RefreshAsync(string refreshToken, CancellationToken cancellationToken);

    /// <summary>Revokes a refresh token at the API's revocation endpoint. Best effort: returns false on failure.</summary>
    Task<bool> RevokeRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken);
}
