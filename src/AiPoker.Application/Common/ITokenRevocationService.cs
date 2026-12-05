namespace AiPoker.Application.Common;

/// <summary>Revokes issued access and refresh tokens so they stop working immediately.</summary>
public interface ITokenRevocationService
{
    Task<int> RevokeForAccountAsync(Guid accountId, CancellationToken cancellationToken);

    Task<int> RevokeForPersonaAsync(Guid personaId, CancellationToken cancellationToken);
}
