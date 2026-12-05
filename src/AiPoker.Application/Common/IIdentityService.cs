namespace AiPoker.Application.Common;

public sealed record IdentityUserInfo(Guid AccountId, string Email, bool IsSystemAdmin, bool IsLockedOut);

/// <summary>Login identities live in ASP.NET Core Identity; this keeps the application layer free of it.</summary>
public interface IIdentityService
{
    Task<IReadOnlyList<string>> CreateUserAsync(Guid accountId, string email, string password, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> ChangePasswordAsync(Guid accountId, string currentPassword, string newPassword, CancellationToken cancellationToken);

    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);

    Task<string?> FindEmailAsync(Guid accountId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, IdentityUserInfo>> FindUsersAsync(IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken);

    /// <summary>Accounts whose email contains <paramref name="search"/>.</summary>
    Task<IReadOnlyList<Guid>> FindAccountIdsByEmailAsync(string search, CancellationToken cancellationToken);

    /// <summary>Locks the login so the account cannot sign in, or unlocks it.</summary>
    Task SetLockedOutAsync(Guid accountId, bool lockedOut, CancellationToken cancellationToken);
}

/// <summary>OAuth client registrations for AI personas (client credentials flow).</summary>
public interface IAiClientRegistry
{
    /// <returns>The generated client secret. It is not stored in plain text and cannot be read again.</returns>
    Task<string> CreateClientAsync(Guid personaId, string displayName, CancellationToken cancellationToken);

    Task<string> RotateSecretAsync(Guid personaId, CancellationToken cancellationToken);

    Task DeleteClientAsync(Guid personaId, CancellationToken cancellationToken);
}

/// <summary>Revokes issued access and refresh tokens so they stop working immediately.</summary>
public interface ITokenRevocationService
{
    Task<int> RevokeForAccountAsync(Guid accountId, CancellationToken cancellationToken);

    Task<int> RevokeForPersonaAsync(Guid personaId, CancellationToken cancellationToken);
}
