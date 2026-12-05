namespace AiPoker.Contracts.Progression;

/// <summary>XP details are only included when viewing one of your own personas.</summary>
public sealed record PersonaXpDto(decimal CurrentXp, decimal AllTimeXp, decimal XpIntoLevel, int XpForNextLevel, decimal PercentToNextLevel);
