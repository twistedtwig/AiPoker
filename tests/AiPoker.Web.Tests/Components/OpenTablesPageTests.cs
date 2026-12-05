using AiPoker.Contracts.Realtime;
using AiPoker.Contracts.Tables;
using AiPoker.Web.Api;
using AiPoker.Web.Authentication;
using AiPoker.Web.Components.Pages;
using AiPoker.Web.Realtime;
using AiPoker.Web.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AiPoker.Web.Tests.Components;

public class OpenTablesPageTests : ComponentTestBase
{
    private Mock<IAiPokerApiClient> _api = null!;
    private FakeTableHubClient _hub = null!;

    [SetUp]
    public void SetUp()
    {
        _api = new Mock<IAiPokerApiClient>();
        _hub = new FakeTableHubClient();
        Context.Services.AddLogging();
        Context.Services.AddSingleton(_api.Object);
        Context.Services.AddSingleton<ITableHubClient>(_hub);
        SetUpTables(Summary(new TableRequirementsDto(null, null, null, "Any"), true, null));
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        await _hub.DisposeAsync();
    }

    [Test]
    public void Render_GivenOpenTables_ListsThemWithSeatCounts()
    {
        var page = Render<OpenTables>();

        page.WaitForAssertion(() => page.Find(".seats-taken").TextContent.ShouldBe("1 / 6"));
        _hub.IsStarted.ShouldBeTrue();
    }

    [Test]
    public async Task LobbyEvent_GivenSeatsTaken_UpdatesSeatCountWithoutRefetching()
    {
        var page = Render<OpenTables>();
        page.WaitForAssertion(() => page.FindAll(".table-row").Count.ShouldBe(1));
        _api.Invocations.Clear();

        await _hub.PublishLobbyEventAsync(new LobbyEventEnvelope("SeatTaken", TestTables.TableId, 4, 6, true));

        page.WaitForAssertion(() => page.Find(".seats-taken").TextContent.ShouldBe("4 / 6"));
        _api.Verify(api => api.FindOpenTablesAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Render_GivenTableAnyoneCanJoin_ShowsAreaAndEnabledJoin()
    {
        var page = Render<OpenTables>();

        page.WaitForAssertion(() => page.Find(".table-area").TextContent.ShouldBe("Main hall"));
        page.Find(".table-requirements").TextContent.ShouldContain("Anyone");
        page.Find("a.join-table").GetAttribute("href").ShouldBe($"tables/{TestTables.TableId}");
        page.FindAll(".watch-table").ShouldBeEmpty();
        page.FindAll(".cannot-sit-reason").ShouldBeEmpty();
    }

    [Test]
    public void Render_GivenRequirements_ShowsEachRequirement()
    {
        SetUpTables(Summary(new TableRequirementsDto(3, 10, 500, "HumanOnly"), true, null));

        var page = Render<OpenTables>();

        page.WaitForAssertion(() => page.FindAll(".table-requirement").Select(badge => badge.TextContent)
            .ShouldBe(["Levels 3–10", "Humans only", "Needs 500 credits"]));
    }

    [Test]
    public void Render_GivenCannotSit_ShowsReasonDisablesJoinAndAllowsWatching()
    {
        SetUpTables(Summary(new TableRequirementsDto(5, null, null, "Any"), false, "You need to be at least level 5."));

        var page = Render<OpenTables>();

        page.WaitForAssertion(() => page.Find(".cannot-sit-reason").TextContent.ShouldBe("You need to be at least level 5."));
        page.Find("button.join-table").HasAttribute("disabled").ShouldBeTrue();
        page.FindAll("a.join-table").ShouldBeEmpty();
        page.Find("a.watch-table").GetAttribute("href").ShouldBe($"tables/{TestTables.TableId}");
    }

    [Test]
    public void Render_GivenSystemAdmin_ShowsNoteAndNoJoinButtons()
    {
        SignInAs("Root", SystemRoles.SystemAdmin);
        SetUpTables(Summary(new TableRequirementsDto(null, null, null, "Any"), false, "System administrators cannot play."));

        var page = Render<OpenTables>();

        page.WaitForAssertion(() => page.FindAll(".table-row").Count.ShouldBe(1));
        page.Find(".admin-play-note").TextContent.ShouldContain("system administrator");
        page.FindAll(".join-table").ShouldBeEmpty();
        page.FindAll(".watch-table").ShouldBeEmpty();
    }

    private static TableSummaryDto Summary(TableRequirementsDto requirements, bool canSit, string? cannotSitReason)
    {
        return new TableSummaryDto(TestTables.TableId, "Texas holdem Limited", Guid.NewGuid(), "Hold'em", 6, 1, true, true, TestTables.FixedLimitInfo, Guid.NewGuid(), "Main hall", requirements, canSit, cannotSitReason);
    }

    private void SetUpTables(params TableSummaryDto[] tables)
    {
        _api.Setup(api => api.FindOpenTablesAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResult<IReadOnlyList<TableSummaryDto>>.Succeeded(tables));
    }
}
