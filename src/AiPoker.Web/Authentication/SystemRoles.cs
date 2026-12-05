using System.Security.Claims;

namespace AiPoker.Web.Authentication;

public static class SystemRoles
{
    /// <summary>The "role" claim value the API puts in the tokens of system administrators.</summary>
    public const string SystemAdmin = "SystemAdmin";

    public static bool IsSystemAdmin(this ClaimsPrincipal? user)
    {
        return user?.Identity?.IsAuthenticated == true && user.IsInRole(SystemAdmin);
    }
}
