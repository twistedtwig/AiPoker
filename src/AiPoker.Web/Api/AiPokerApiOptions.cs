namespace AiPoker.Web.Api;

public sealed class AiPokerApiOptions
{
    public const string SectionName = "Api";

    /// <summary>Root URL of AI Poker API, e.g. https://localhost:7080. Also the OpenID Connect authority.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    public Uri GetBaseUri()
    {
        if (!Uri.TryCreate(BaseUrl, UriKind.Absolute, out var baseUri))
        {
            throw new InvalidOperationException("Configuration value Api:BaseUrl must be an absolute URL.");
        }

        return new Uri(baseUri.AbsoluteUri.TrimEnd('/') + "/");
    }
}
