namespace AiPoker.Application.Common;

/// <summary>Login identities live in ASP.NET Core Identity; this keeps the application layer free of it.</summary>
public interface IIdentityService
{
    Task<IReadOnlyList<string>> CreateUserAsync(Guid accountId, string email, string password, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> ChangePasswordAsync(Guid accountId, string currentPassword, string newPassword, CancellationToken cancellationToken);

    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);

    Task<string?> GetEmailAsync(Guid accountId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, IdentityUserInfo>> FindUsersAsync(IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken);

    /// <summary>Accounts whose email contains <paramref name="search"/>.</summary>
    Task<IReadOnlyList<Guid>> FindAccountIdsByEmailAsync(string search, CancellationToken cancellationToken);

    /// <summary>Locks the login so the account cannot sign in, or unlocks it.</summary>
    Task SetLockedOutAsync(Guid accountId, bool lockedOut, CancellationToken cancellationToken);
}
