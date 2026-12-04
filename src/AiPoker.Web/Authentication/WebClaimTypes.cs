namespace AiPoker.Web.Authentication;

public static class WebClaimTypes
{
    public const string Name = "name";

    public const string Role = "role";

    /// <summary>Random id added at sign-in; keys the server-side token session shared by requests and circuits.</summary>
    public const string TokenSession = "aipoker_web_session";
}
