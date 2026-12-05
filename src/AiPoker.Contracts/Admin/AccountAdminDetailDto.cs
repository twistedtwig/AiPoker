namespace AiPoker.Contracts.Admin;

public sealed record AccountAdminDetailDto(
    Guid AccountId,
    string Email,
    string DisplayName,
    DateTimeOffset CreatedUtc,
    bool IsDisabled,
    DateTimeOffset? DisabledUtc,
    bool IsSystemAdmin,
    long CurrentCredits,
    long TotalCreditsObtained,
    IReadOnlyList<PersonaAdminDto> Personas,
    IReadOnlyList<SeatAdminDto> Seats,
    IReadOnlyList<CreditTransactionDto> RecentTransactions);
