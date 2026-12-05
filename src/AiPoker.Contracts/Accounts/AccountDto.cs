namespace AiPoker.Contracts.Accounts;

public sealed record AccountDto(
    Guid AccountId,
    string Email,
    string DisplayName,
    long CurrentCredits,
    long TotalCreditsObtained,
    IReadOnlyList<PersonaDto> Personas);
