using AiPoker.Contracts;
using AiPoker.Web.Api;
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
        var table = new TableSummaryDto(TestTables.TableId, "Texas holdem Limited", Guid.NewGuid(), "Hold'em", 6, 1, true, true, TestTables.FixedLimitInfo);
        _api.Setup(api => api.FindOpenTablesAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResult<IReadOnlyList<TableSummaryDto>>.Succeeded([table]));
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
}
