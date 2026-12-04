namespace AiPoker.Web.Authentication;

public interface IAccessTokenProvider
{
    /// <summary>A valid access token for the signed-in user, or null when nobody is signed in or the session ended.</summary>
    Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default);
}
