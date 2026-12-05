namespace AiPoker.Contracts.Progression;

public sealed record RankingListDto(
    string Metric,
    string Period,
    DateOnly? PeriodStart,
    Guid? GameTypeId,
    Guid? AreaId,
    int MinimumHands,
    IReadOnlyList<RankingDto> Items);
