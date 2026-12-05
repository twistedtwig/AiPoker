namespace AiPoker.Contracts;

public sealed record RegisterAccountRequest(string Email, string DisplayName, string Password);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record AccountDto(
    Guid AccountId,
    string Email,
    string DisplayName,
    long CurrentCredits,
    long TotalCreditsObtained,
    IReadOnlyList<PersonaDto> Personas);

public sealed record PersonaDto(Guid PersonaId, string Name, string Type, bool IsActive, DateTimeOffset CreatedUtc, int Level = 1);

public sealed record CreateAiPersonaRequest(string Name);

/// <summary>The client secret is only ever returned here (and on rotation); the server stores only its hash.</summary>
public sealed record AiPersonaCredentialsDto(Guid PersonaId, string Name, string ClientId, string ClientSecret);

public sealed record CurrentActorDto(Guid AccountId, Guid PersonaId, string PersonaName, string ActorType, bool IsSystemAdmin = false);
