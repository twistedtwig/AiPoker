namespace AiPoker.Web.Authentication;

public sealed class WebAuthenticationOptions
{
    public const string SectionName = "Auth";

    public string ClientId { get; set; } = "aipoker-web";

    public string ClientSecret { get; set; } = string.Empty;

    public bool RequireHttpsMetadata { get; set; } = true;
}
