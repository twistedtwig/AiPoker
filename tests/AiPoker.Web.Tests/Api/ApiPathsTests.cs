using AiPoker.Contracts.Progression;
using AiPoker.Web.Api;

namespace AiPoker.Web.Tests.Api;

public class ApiPathsTests
{
    [Test]
    public void Rankings_GivenNoFilters_ReturnsBarePath()
    {
        ApiPaths.Rankings(new RankingQuery()).ShouldBe("api/v1/rankings");
    }

    [Test]
    public void Rankings_GivenEveryFilter_IncludesThemInOrder()
    {
        var gameTypeId = Guid.Parse("8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0001");
        var areaId = Guid.Parse("8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0002");
        var query = new RankingQuery(RankingMetrics.PercentHandsWon, RankingPeriods.Week, gameTypeId, areaId, 3, 10, 50, new DateOnly(2026, 3, 9), 20);

        var path = ApiPaths.Rankings(query);

        path.ShouldBe($"api/v1/rankings?metric=PercentHandsWon&period=Week&gameTypeId={gameTypeId}&areaId={areaId}&minimumLevel=3&maximumLevel=10&minimumHands=50&date=2026-03-09&count=20");
    }

    [Test]
    public void Rankings_GivenOnlyMaximumLevel_OmitsOtherParameters()
    {
        ApiPaths.Rankings(new RankingQuery(MaximumLevel: 4)).ShouldBe("api/v1/rankings?maximumLevel=4");
    }

    [TestCase(null, "api/v1/admin/accounts?page=2&pageSize=25")]
    [TestCase("", "api/v1/admin/accounts?page=2&pageSize=25")]
    [TestCase("  ann  ", "api/v1/admin/accounts?search=ann&page=2&pageSize=25")]
    [TestCase("a&b c", "api/v1/admin/accounts?search=a%26b%20c&page=2&pageSize=25")]
    public void AdminAccounts_GivenSearch_EscapesAndOmitsEmptySearch(string? search, string expected)
    {
        ApiPaths.AdminAccounts(search, 2, 25).ShouldBe(expected);
    }

    [TestCase(null, null, "api/v1/admin/jobs?page=1&pageSize=50")]
    [TestCase("Failed", null, "api/v1/admin/jobs?status=Failed&page=1&pageSize=50")]
    [TestCase("Scheduled", "Statistics", "api/v1/admin/jobs?status=Scheduled&jobType=Statistics&page=1&pageSize=50")]
    public void AdminJobs_GivenFilters_BuildsQueryString(string? status, string? jobType, string expected)
    {
        ApiPaths.AdminJobs(status, jobType, 1, 50).ShouldBe(expected);
    }
}
