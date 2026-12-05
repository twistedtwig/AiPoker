namespace AiPoker.Contracts.Progression;

/// <param name="Value">The ranked number: current XP, % of hands won, largest pot won or net credits won.</param>
public sealed record RankingDto(
    int Position,
    Guid PersonaId,
    string PersonaName,
    bool IsAi,
    int Level,
    decimal Value,
    int HandsPlayed,
    int HandsWon,
    long NetCredits,
    long LargestPotWon);
