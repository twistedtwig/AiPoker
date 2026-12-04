namespace AiPoker.Web.Authentication;

public interface ITokenRefreshClient
{
    /// <summary>Redeems a refresh token at the API's token endpoint. Returns null when the API refuses it.</summary>
    Task<TokenSet?> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
}
