using AiPoker.Contracts.Progression;
using AiPoker.Contracts.Tables;
using AiPoker.Web.Api;
using AiPoker.Web.Components.Pages;
using AiPoker.Web.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AiPoker.Web.Tests.Components;

public class RankingsPageTests : ComponentTestBase
{
    private Mock<IAiPokerApiClient> _api = null!;
    private List<RankingQuery> _queries = null!;

    [SetUp]
    public void SetUp()
    {
        _queries = [];
        _api = new Mock<IAiPokerApiClient>();
        Context.Services.AddSingleton(_api.Object);
        _api.Setup(api => api.FindGameTypesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResult<IReadOnlyList<GameTypeDto>>.Succeeded([new GameTypeDto(TestProgression.TexasHoldemId, "Texas hold'em", "Poker", "", 2, 9)]));
        _api.Setup(api => api.FindAreasAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResult<IReadOnlyList<AreaDto>>.Succeeded(
            [
                new AreaDto(Guid.NewGuid(), "Main hall", "Public", true),
                new AreaDto(Guid.NewGuid(), "Practice room", "Practice", false),
            ]));
        SetUpRankings(TestProgression.RankingList(RankingMetrics.Xp, TestProgression.Ranking(1, "RoboBot", isAi: true, level: 5, value: 1234.5m, handsPlayed: 200, handsWon: 61)));
    }

    [Test]
    public void Render_GivenRankings_ShowsLevelValueHandsAndProfileLink()
    {
        var page = Render<Rankings>();

        page.WaitForAssertion(() => page.FindAll(".ranking-row").Count.ShouldBe(1));
        var row = page.Find(".ranking-row");
        row.QuerySelector(".persona-link")!.GetAttribute("href").ShouldStartWith("personas/");
        row.QuerySelector(".persona-type")!.TextContent.ShouldBe("AI");
        row.QuerySelector(".ranking-level")!.TextContent.ShouldBe("5");
        row.QuerySelector(".ranking-value")!.TextContent.ShouldBe("1,234.5");
        row.TextContent.ShouldContain("200");
        row.TextContent.ShouldContain("61");
        page.Find(".ranking-value-header").TextContent.ShouldBe("XP");
        _queries.ShouldHaveSingleItem().ShouldBe(new RankingQuery(RankingMetrics.Xp, RankingPeriods.AllTime));
    }

    [Test]
    public void Render_GivenNoRankings_ShowsEmptyStateAndExplanation()
    {
        SetUpRankings(TestProgression.RankingList(RankingMetrics.Xp));

        var page = Render<Rankings>();

        page.WaitForAssertion(() => page.Find(".rankings-empty").TextContent.ShouldContain("Nobody has been ranked"));
        var explanation = page.Find(".rankings-explanation").TextContent;
        explanation.ShouldContain("XP-earning areas");
        explanation.ShouldContain("at least 50 hands");
    }

    [Test]
    public void Render_GivenAreas_ListsOnlyXpEarningAreas()
    {
        var page = Render<Rankings>();

        page.WaitForAssertion(() => page.FindAll("#ranking-area option").Select(option => option.TextContent).ShouldBe(["All XP areas", "Main hall"]));
        page.FindAll("#ranking-game-type option").Count.ShouldBe(2);
    }

    [Test]
    public void ChangeMetric_GivenPercentHandsWon_ShowsMinimumHandsAndReloads()
    {
        var page = Render<Rankings>();
        page.WaitForAssertion(() => page.FindAll(".ranking-row").Count.ShouldBe(1));
        page.FindAll("#ranking-minimum-hands").ShouldBeEmpty();

        SetUpRankings(TestProgression.RankingList(RankingMetrics.PercentHandsWon, TestProgression.Ranking(1, "Ann", value: 42.5m)));
        page.Find("#ranking-metric").Change(RankingMetrics.PercentHandsWon);
        page.Find("#ranking-minimum-hands").Change("100");

        page.WaitForAssertion(() => page.Find(".ranking-value").TextContent.ShouldBe("42.5%"));
        page.Find(".ranking-value-header").TextContent.ShouldBe("% hands won");
        _queries.Last().ShouldBe(new RankingQuery(RankingMetrics.PercentHandsWon, RankingPeriods.AllTime, MinimumHands: 100));
    }

    [Test]
    public void ChangeFilters_GivenPeriodAndLevels_SendsThemToApi()
    {
        var page = Render<Rankings>();
        page.WaitForAssertion(() => page.FindAll(".ranking-row").Count.ShouldBe(1));

        page.Find("#ranking-period").Change(RankingPeriods.Month);
        page.Find("#ranking-minimum-level").Change("3");
        page.Find("#ranking-maximum-level").Change("8");
        page.Find("#ranking-game-type").Change(TestProgression.TexasHoldemId.ToString());

        _queries.Last().ShouldBe(new RankingQuery(RankingMetrics.Xp, RankingPeriods.Month, TestProgression.TexasHoldemId, null, 3, 8));
    }

    private void SetUpRankings(RankingListDto list)
    {
        _api.Setup(api => api.FindRankingsAsync(It.IsAny<RankingQuery>(), It.IsAny<CancellationToken>()))
            .Callback((RankingQuery query, CancellationToken _) => _queries.Add(query))
            .ReturnsAsync(ApiResult<RankingListDto>.Succeeded(list));
    }
}
