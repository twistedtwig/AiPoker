namespace AiPoker.Contracts.Tables;

/// <summary>Who may sit at a table. Null limits mean no limit.</summary>
public sealed record TableRequirementsDto(int? MinimumLevel, int? MaximumLevel, long? MinimumAccountCredits, string AllowedPersonaTypes);
