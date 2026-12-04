using AiPoker.Application.Common;
using Microsoft.AspNetCore.Identity;

namespace AiPoker.Infrastructure.Identity;

public sealed class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public IdentityService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<IReadOnlyList<string>> CreateUserAsync(Guid accountId, string email, string password, CancellationToken cancellationToken)
    {
        var user = new ApplicationUser { Id = accountId, UserName = email, Email = email };
        var result = await _userManager.CreateAsync(user, password);
        return result.Errors.Select(error => error.Description).ToList();
    }

    public async Task<IReadOnlyList<string>> ChangePasswordAsync(Guid accountId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(accountId.ToString());
        if (user is null)
        {
            return ["Account not found."];
        }

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        return result.Errors.Select(error => error.Description).ToList();
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken)
    {
        return await _userManager.FindByEmailAsync(email) is not null;
    }

    public async Task<string?> FindEmailAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(accountId.ToString());
        return user?.Email;
    }
}
