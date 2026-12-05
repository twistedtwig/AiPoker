using AiPoker.Contracts.Progression;

namespace AiPoker.Web.Tests.Support;

public static class TestProgression
{
    public static readonly Guid PersonaId = Guid.Parse("8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0101");

    public static readonly Guid TexasHoldemId = Guid.Parse("8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0102");

    public static RankingDto Ranking(int position, string name, bool isAi = false, int level = 1, decimal value = 0, int handsPlayed = 10, int handsWon = 3)
    {
        return new RankingDto(position, Guid.NewGuid(), name, isAi, level, value, handsPlayed, handsWon, 0, 0);
    }

    public static RankingListDto RankingList(string metric, params RankingDto[] items)
    {
        return new RankingListDto(metric, RankingPeriods.AllTime, null, null, null, 50, items);
    }

    public static GameStatisticsSummaryDto TexasHoldemSummary()
    {
        return new GameStatisticsSummaryDto(TexasHoldemId, "Texas hold'em", 120, 30, 90, 25m, 40m, 55m, 5.5m, 2.1m, 340, 210);
    }

    public static TexasHoldemStatisticsDto Statistics(string period, decimal? percentHandsEntered)
    {
        return new TexasHoldemStatisticsDto(period, new DateOnly(2026, 1, 1), 100, percentHandsEntered, 10m, 20m, 30m, 40m, 35m, 25m, 50m, 45m, null, null, 4m, 12m, 1.5m, 4m, 2m);
    }

    public static PersonaProfileDto OwnProfile()
    {
        return new PersonaProfileDto(
            PersonaId,
            "Ann",
            false,
            3,
            new DateTimeOffset(2025, 6, 1, 0, 0, 0, TimeSpan.Zero),
            true,
            new PersonaXpDto(450m, 600m, 150m, 500, 30m),
            [new BadgeAwardDto(Guid.NewGuid(), "First win", "Won a hand", new DateTimeOffset(2025, 6, 2, 0, 0, 0, TimeSpan.Zero))],
            [TexasHoldemSummary()],
            [Statistics(RankingPeriods.AllTime, 22.5m), Statistics(RankingPeriods.Week, null)]);
    }

    public static PersonaProfileDto OtherProfile(IReadOnlyList<BadgeAwardDto> badges, IReadOnlyList<GameStatisticsSummaryDto>? games = null)
    {
        return new PersonaProfileDto(PersonaId, "RoboBot", true, 7, new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero), false, null, badges, games ?? [], null);
    }
}
