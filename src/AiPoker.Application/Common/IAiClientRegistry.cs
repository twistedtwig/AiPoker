namespace AiPoker.Application.Common;

/// <summary>OAuth client registrations for AI personas (client credentials flow).</summary>
public interface IAiClientRegistry
{
    /// <returns>The generated client secret. It is not stored in plain text and cannot be read again.</returns>
    Task<string> CreateClientAsync(Guid personaId, string displayName, CancellationToken cancellationToken);

    Task<string> RotateSecretAsync(Guid personaId, CancellationToken cancellationToken);

    Task DeleteClientAsync(Guid personaId, CancellationToken cancellationToken);
}
