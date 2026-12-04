using System.Security.Cryptography;
using AiPoker.Application.Common;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AiPoker.Infrastructure.Identity;

/// <summary>Each AI persona is a confidential OAuth client (client id = persona id) using the client credentials flow.</summary>
public sealed class OpenIddictAiClientRegistry : IAiClientRegistry
{
    private readonly IOpenIddictApplicationManager _applicationManager;

    public OpenIddictAiClientRegistry(IOpenIddictApplicationManager applicationManager)
    {
        _applicationManager = applicationManager;
    }

    public async Task<string> CreateClientAsync(Guid personaId, string displayName, CancellationToken cancellationToken)
    {
        var secret = GenerateSecret();
        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = personaId.ToString(),
            ClientSecret = secret,
            ClientType = ClientTypes.Confidential,
            DisplayName = $"AI persona: {displayName}",
            Permissions =
            {
                Permissions.Endpoints.Token,
                Permissions.Endpoints.Revocation,
                Permissions.GrantTypes.ClientCredentials,
                Permissions.Prefixes.Scope + AiPokerClaims.ApiScope,
            },
        };
        await _applicationManager.CreateAsync(descriptor, cancellationToken);
        return secret;
    }

    public async Task<string> RotateSecretAsync(Guid personaId, CancellationToken cancellationToken)
    {
        var application = await _applicationManager.FindByClientIdAsync(personaId.ToString(), cancellationToken)
            ?? throw new InvalidOperationException("No client is registered for this persona.");
        var descriptor = new OpenIddictApplicationDescriptor();
        await _applicationManager.PopulateAsync(descriptor, application, cancellationToken);
        var secret = GenerateSecret();
        descriptor.ClientSecret = secret;
        await _applicationManager.UpdateAsync(application, descriptor, cancellationToken);
        return secret;
    }

    public async Task DeleteClientAsync(Guid personaId, CancellationToken cancellationToken)
    {
        var application = await _applicationManager.FindByClientIdAsync(personaId.ToString(), cancellationToken);
        if (application is not null)
        {
            await _applicationManager.DeleteAsync(application, cancellationToken);
        }
    }

    private static string GenerateSecret()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
