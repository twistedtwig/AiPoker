namespace AiPoker.Web.Authentication;

public static class ReturnUrls
{
    /// <summary>Only local paths are allowed as return URLs, to avoid open redirects.</summary>
    public static string MakeLocal(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return "/";
        }

        if (Uri.TryCreate(returnUrl, UriKind.Absolute, out var absolute) && absolute.Scheme is "http" or "https")
        {
            return "/";
        }

        var path = returnUrl.StartsWith('/') ? returnUrl : "/" + returnUrl;
        if (path.StartsWith("//", StringComparison.Ordinal) || path.StartsWith("/\\", StringComparison.Ordinal))
        {
            return "/";
        }

        return path;
    }
}
