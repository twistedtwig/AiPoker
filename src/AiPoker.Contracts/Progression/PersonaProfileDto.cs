namespace AiPoker.Contracts.Progression;

public sealed record PersonaProfileDto(
    Guid PersonaId,
    string Name,
    bool IsAi,
    int Level,
    DateTimeOffset CreatedUtc,
    bool IsMine,
    PersonaXpDto? Xp,
    IReadOnlyList<BadgeAwardDto> Badges,
    IReadOnlyList<GameStatisticsSummaryDto> Games,
    IReadOnlyList<TexasHoldemStatisticsDto>? TexasHoldem);
