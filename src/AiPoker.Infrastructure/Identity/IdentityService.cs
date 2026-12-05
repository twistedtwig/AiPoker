using AiPoker.Application.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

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

    public async Task<IReadOnlyDictionary<Guid, IdentityUserInfo>> FindUsersAsync(IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken)
    {
        var users = await _userManager.Users.Where(user => accountIds.Contains(user.Id)).ToListAsync(cancellationToken);
        var admins = (await _userManager.GetUsersInRoleAsync(AiPokerClaims.SystemAdminRole)).Select(user => user.Id).ToHashSet();
        return users.ToDictionary(
            user => user.Id,
            user => new IdentityUserInfo(user.Id, user.Email ?? string.Empty, admins.Contains(user.Id), user.LockoutEnd is not null && user.LockoutEnd > DateTimeOffset.UtcNow));
    }

    public async Task<IReadOnlyList<Guid>> FindAccountIdsByEmailAsync(string search, CancellationToken cancellationToken)
    {
        var normalised = search.Trim().ToUpperInvariant();
        return await _userManager.Users
            .Where(user => user.NormalizedEmail != null && user.NormalizedEmail.Contains(normalised))
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task SetLockedOutAsync(Guid accountId, bool lockedOut, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(accountId.ToString())
            ?? throw new InvalidOperationException("Account not found.");
        EnsureSucceeded(await _userManager.SetLockoutEnabledAsync(user, true));
        EnsureSucceeded(await _userManager.SetLockoutEndDateAsync(user, lockedOut ? DateTimeOffset.MaxValue : null));
        if (!lockedOut)
        {
            EnsureSucceeded(await _userManager.ResetAccessFailedCountAsync(user));
        }

        EnsureSucceeded(await _userManager.UpdateSecurityStampAsync(user));
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }
}
