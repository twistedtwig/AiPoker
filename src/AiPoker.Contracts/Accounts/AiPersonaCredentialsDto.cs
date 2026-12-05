namespace AiPoker.Contracts.Accounts;

/// <summary>The client secret is only ever returned here (and on rotation); the server stores only its hash.</summary>
public sealed record AiPersonaCredentialsDto(Guid PersonaId, string Name, string ClientId, string ClientSecret);
