using Microsoft.AspNetCore.Identity;

namespace AiPoker.Infrastructure.Identity;

/// <summary>Login identity. Its id is the account id.</summary>
public class ApplicationUser : IdentityUser<Guid>
{
}
