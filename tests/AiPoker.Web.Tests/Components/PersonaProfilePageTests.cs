using System.Net;
using AiPoker.Contracts.Progression;
using AiPoker.Web.Api;
using AiPoker.Web.Components.Pages;
using AiPoker.Web.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AiPoker.Web.Tests.Components;

public class PersonaProfilePageTests : ComponentTestBase
{
    private Mock<IAiPokerApiClient> _api = null!;

    [SetUp]
    public void SetUp()
    {
        _api = new Mock<IAiPokerApiClient>();
        Context.Services.AddSingleton(_api.Object);
    }

    [Test]
    public void Render_GivenOwnPersona_ShowsXpCardWithProgress()
    {
        SetUpProfile(TestProgression.OwnProfile());

        var page = RenderPage();

        page.WaitForAssertion(() => page.Find(".profile-name").TextContent.ShouldBe("Ann"));
        page.Find(".profile-level").TextContent.ShouldBe("Level 3");
        page.Find(".persona-type").TextContent.ShouldBe("Human");
        page.Find(".profile-created").TextContent.ShouldContain("2025-06-01");
        page.Find(".xp-current").TextContent.ShouldBe("450");
        page.Find(".xp-all-time").TextContent.ShouldBe("600");
        page.Find(".xp-progress-text").TextContent.ShouldContain("150 / 500 XP towards level 4");
        page.Find(".xp-progress-bar").GetAttribute("style").ShouldBe("width: 30%");
    }

    [Test]
    public void Render_GivenOwnPersona_ShowsTexasHoldemStatisticsPerPeriodWithDashes()
    {
        SetUpProfile(TestProgression.OwnProfile());

        var page = RenderPage();

        page.WaitForAssertion(() => page.FindAll(".texas-holdem-table").Count.ShouldBe(1));
        page.FindAll(".texas-holdem-table thead th").Select(header => header.TextContent)
            .ShouldBe(["Statistic", "All time", "This year", "This month", "This week", "Today"]);
        var handsEntered = page.FindAll(".statistic-row").Single(row => row.QuerySelector("th")!.TextContent == "Hands entered");
        handsEntered.QuerySelectorAll("td").Select(cell => cell.TextContent).ShouldBe(["22.5%", "–", "–", "–", "–"]);
        page.Find(".game-row").TextContent.ShouldContain("Texas hold'em");
    }

    [Test]
    public void Render_GivenOtherPersona_HidesXpAndStatisticsButShowsRepeatedBadges()
    {
        var badgeId = Guid.NewGuid();
        SetUpProfile(TestProgression.OtherProfile(
        [
            new BadgeAwardDto(badgeId, "Big pot", "Won a pot of 1000", new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero)),
            new BadgeAwardDto(badgeId, "Big pot", "Won a pot of 1000", new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero)),
        ]));

        var page = RenderPage();

        page.WaitForAssertion(() => page.Find(".profile-name").TextContent.ShouldBe("RoboBot"));
        page.Find(".persona-type").TextContent.ShouldBe("AI");
        page.FindAll(".xp-card").ShouldBeEmpty();
        page.FindAll(".texas-holdem-table").ShouldBeEmpty();
        var awards = page.FindAll(".badge-award");
        awards.Count.ShouldBe(2);
        awards[0].TextContent.ShouldContain("2026-03-01");
        awards[1].TextContent.ShouldContain("2026-02-01");
    }

    [Test]
    public void Render_GivenNoBadgesOrGames_ShowsEmptyStates()
    {
        SetUpProfile(TestProgression.OtherProfile([]));

        var page = RenderPage();

        page.WaitForAssertion(() => page.Find(".badges-empty").TextContent.ShouldBe("No badges yet."));
        page.Find(".games-empty").TextContent.ShouldContain("No hands played yet");
    }

    [Test]
    public void Render_GivenUnknownPersona_ShowsApiError()
    {
        _api.Setup(api => api.GetPersonaProfileAsync(TestProgression.PersonaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResult<PersonaProfileDto>.Failed(HttpStatusCode.NotFound, ApiResult.CreateValidation("Persona not found.")));

        var page = RenderPage();

        page.WaitForAssertion(() => page.Find(".api-errors").TextContent.ShouldContain("Persona not found."));
    }

    private void SetUpProfile(PersonaProfileDto profile)
    {
        _api.Setup(api => api.GetPersonaProfileAsync(TestProgression.PersonaId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResult<PersonaProfileDto>.Succeeded(profile));
    }

    private IRenderedComponent<PersonaProfile> RenderPage()
    {
        return Render<PersonaProfile>(parameters => parameters.Add(page => page.PersonaId, TestProgression.PersonaId));
    }
}
