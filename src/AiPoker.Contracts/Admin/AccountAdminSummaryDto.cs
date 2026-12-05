namespace AiPoker.Contracts.Admin;

public sealed record AccountAdminSummaryDto(
    Guid AccountId,
    string Email,
    string DisplayName,
    DateTimeOffset CreatedUtc,
    bool IsDisabled,
    bool IsSystemAdmin,
    long CurrentCredits,
    int PersonaCount);
