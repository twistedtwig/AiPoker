namespace AiPoker.Web.Authentication;

/// <summary>Latest tokens per sign-in session, shared by the HTTP requests and Blazor circuits of that session.</summary>
public interface ITokenSessionStore
{
    Task<TokenSet?> GetAsync(string sessionKey, CancellationToken cancellationToken);

    Task SetAsync(string sessionKey, TokenSet tokens, CancellationToken cancellationToken);

    Task RemoveAsync(string sessionKey, CancellationToken cancellationToken);
}
