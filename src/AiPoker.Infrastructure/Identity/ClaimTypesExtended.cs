namespace AiPoker.Infrastructure.Identity;

/// <summary>Claims carried by every access token, website or API.</summary>
public static class AiPokerClaims
{
    public const string AccountId = "account_id";
    public const string PersonaId = "persona_id";
    public const string PersonaName = "persona_name";
    public const string ActorType = "actor_type";
    public const string SystemAdminRole = "SystemAdmin";
    public const string ApiScope = "aipoker_api";
    public const string WebClientId = "aipoker-web";
}
