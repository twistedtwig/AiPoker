namespace AiPoker.Web.Authentication;

/// <param name="RequiresSignIn">Set when refreshing failed; the user has to sign in again.</param>
public sealed record TokenSet(string AccessToken, string? RefreshToken, DateTimeOffset ExpiresAtUtc, bool RequiresSignIn = false)
{
    public static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(2);

    public bool IsExpiringSoon(DateTimeOffset now)
    {
        return ExpiresAtUtc - now <= RefreshMargin;
    }

    public static TokenSet SignInRequired()
    {
        return new TokenSet(string.Empty, null, DateTimeOffset.MinValue, RequiresSignIn: true);
    }
}
