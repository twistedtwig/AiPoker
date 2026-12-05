using System.Net;
using AiPoker.Contracts.Tables;
using AiPoker.Games.Abstractions;
using AiPoker.Web.Api;
using AiPoker.Web.Components.Pages;
using AiPoker.Web.Realtime;
using AiPoker.Web.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AiPoker.Web.Tests.Components;

public class TablePageTests : ComponentTestBase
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
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        await _hub.DisposeAsync();
    }

    [Test]
    public void Render_GivenJoinSucceeds_RendersSeatsAndSubscribesToTable()
    {
        SetUpTable(TestTables.Detail(TestTables.SixSeatsWithTwoPlayers()));

        var page = RenderPage();

        page.WaitForAssertion(() => page.FindAll(".seat").Count.ShouldBe(6));
        _hub.IsStarted.ShouldBeTrue();
        _hub.SubscribedTableIds.ShouldBe([TestTables.TableId]);
        page.Find(".watching").TextContent.ShouldContain("watching");
    }

    [Test]
    public void Render_GivenJoinRejected_ShowsApiErrors()
    {
        _api.Setup(api => api.JoinTableAsync(TestTables.TableId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResult<TableDetailDto>.Failed(HttpStatusCode.Conflict, ApiResult.CreateValidation("The table is closed.")));

        var page = RenderPage();

        page.WaitForAssertion(() => page.Find(".api-errors").TextContent.ShouldContain("The table is closed."));
        page.FindAll(".seat").ShouldBeEmpty();
        _hub.SubscribedTableIds.ShouldBeEmpty();
    }

    [Test]
    public void Render_GivenHandInProgress_ShowsOwnCardsAndBacksForOthers()
    {
        var hand = TestTables.Hand(4, null, aliceCards: ["As", "Kd"]);
        SetUpTable(TestTables.Detail(TestTables.SixSeatsWithTwoPlayers(), mySeatNumber: 1, hand: hand));

        var page = RenderPage();

        page.WaitForAssertion(() => page.FindAll("[data-seat='1'] .face-up").Count.ShouldBe(2));
        page.FindAll("[data-seat='4'] .card-back").Count.ShouldBe(2);
        page.FindAll("[data-seat='4'] .face-up").ShouldBeEmpty();
    }

    [Test]
    public void Render_GivenMyTurn_ShowsOnlyAllowedActionButtons()
    {
        var options = TestTables.Options(1, new AvailableAction(PlayerActionType.Fold, 0, 0), new AvailableAction(PlayerActionType.Call, 1, 1), new AvailableAction(PlayerActionType.Raise, 4, 4));
        var hand = TestTables.Hand(1, options, aliceCards: ["As", "Kd"]);
        SetUpTable(TestTables.Detail(TestTables.SixSeatsWithTwoPlayers(), mySeatNumber: 1, hand: hand, actionDeadlineUtc: TimeProvider.GetUtcNow().AddSeconds(20)));

        var page = RenderPage();

        page.WaitForAssertion(() => page.FindAll(".action-button").Select(button => button.TextContent.Trim()).ShouldBe(["Fold", "Call 1", "Raise to 4"]));
        page.FindAll("[data-action='Check']").ShouldBeEmpty();
        page.Find(".my-turn .turn-countdown").TextContent.ShouldBe("20 s");
    }

    [Test]
    public void Render_GivenOtherPlayersTurn_ShowsNoActionButtons()
    {
        var hand = TestTables.Hand(4, null, aliceCards: ["As", "Kd"]);
        SetUpTable(TestTables.Detail(TestTables.SixSeatsWithTwoPlayers(), mySeatNumber: 1, hand: hand));

        var page = RenderPage();

        page.WaitForAssertion(() => page.FindAll(".seat").Count.ShouldBe(6));
        page.FindAll(".action-button").ShouldBeEmpty();
        page.FindAll(".seat-controls").Count.ShouldBe(1);
    }

    [Test]
    public void Click_GivenFoldButton_CallsApiWithFold()
    {
        var options = TestTables.Options(1, new AvailableAction(PlayerActionType.Fold, 0, 0), new AvailableAction(PlayerActionType.Call, 1, 1));
        var hand = TestTables.Hand(1, options, aliceCards: ["As", "Kd"]);
        SetUpTable(TestTables.Detail(TestTables.SixSeatsWithTwoPlayers(), mySeatNumber: 1, hand: hand));
        _api.Setup(api => api.ActAsync(TestTables.TableId, PlayerActionType.Fold, 0, It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult.Succeeded());
        var page = RenderPage();
        page.WaitForAssertion(() => page.FindAll(".action-button").Count.ShouldBe(2));

        page.Find("[data-action='Fold']").Click();

        _api.Verify(api => api.ActAsync(TestTables.TableId, PlayerActionType.Fold, 0, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Click_GivenActionRejected_ShowsValidationError()
    {
        var options = TestTables.Options(1, new AvailableAction(PlayerActionType.Call, 1, 1));
        var hand = TestTables.Hand(1, options, aliceCards: ["As", "Kd"]);
        SetUpTable(TestTables.Detail(TestTables.SixSeatsWithTwoPlayers(), mySeatNumber: 1, hand: hand));
        _api.Setup(api => api.ActAsync(TestTables.TableId, PlayerActionType.Call, 1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResult.Failed(HttpStatusCode.Conflict, ApiResult.CreateValidation("It is not your turn.")));
        var page = RenderPage();
        page.WaitForAssertion(() => page.FindAll(".action-button").Count.ShouldBe(1));

        page.Find("[data-action='Call']").Click();

        page.WaitForAssertion(() => page.Find(".api-errors").TextContent.ShouldContain("It is not your turn."));
    }

    [Test]
    public void Click_GivenSitHere_TakesSeatAndRefreshes()
    {
        SetUpTable(TestTables.Detail(TestTables.SixSeatsWithTwoPlayers()));
        _api.Setup(api => api.TakeSeatAsync(TestTables.TableId, 2, It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult.Succeeded());
        var page = RenderPage();
        page.WaitForAssertion(() => page.FindAll(".take-seat").Count.ShouldBe(4));
        _api.Invocations.Clear();

        page.Find("[data-seat='2'] .take-seat").Click();

        _api.Verify(api => api.TakeSeatAsync(TestTables.TableId, 2, It.IsAny<CancellationToken>()), Times.Once);
        _api.Verify(api => api.GetTableAsync(TestTables.TableId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task TableEvent_GivenPlayerActed_AddsLogLineAndRefetchesTable()
    {
        SetUpTable(TestTables.Detail(TestTables.SixSeatsWithTwoPlayers()));
        var page = RenderPage();
        page.WaitForAssertion(() => page.FindAll(".seat").Count.ShouldBe(6));
        var seatedTable = TestTables.Detail([.. TestTables.SixSeatsWithTwoPlayers().Select(seat => seat.SeatNumber == 2 ? TestTables.TakenSeat(2, "Carol") : seat)]);
        _api.Setup(api => api.GetTableAsync(TestTables.TableId, It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult<TableDetailDto>.Succeeded(seatedTable));

        await _hub.PublishTableEventAsync(TestTables.Envelope("PlayerActedEvent", new { seatNumber = 4, actionType = "Raise", amountAdded = 3, streetContribution = 4, stack = 96, isAllIn = false, wasTimeout = false, potTotal = 7 }));

        page.WaitForAssertion(() => page.Find(".event-log-entry").TextContent.ShouldContain("Seat 4 raised to 4"));
        page.WaitForAssertion(() => page.Find("[data-seat='2'] .seat-name").TextContent.ShouldContain("Carol"));
    }

    [Test]
    public async Task TableEvent_GivenOtherTable_IsIgnored()
    {
        SetUpTable(TestTables.Detail(TestTables.SixSeatsWithTwoPlayers()));
        var page = RenderPage();
        page.WaitForAssertion(() => page.FindAll(".seat").Count.ShouldBe(6));
        _api.Invocations.Clear();

        await _hub.PublishTableEventAsync(TestTables.Envelope("HandMuckedEvent", new { seatNumber = 2 }) with { TableId = Guid.NewGuid() });

        page.FindAll(".event-log-entry").ShouldBeEmpty();
        _api.Verify(api => api.GetTableAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Click_GivenBuyIn_SendsChosenAmount()
    {
        SetUpTable(TestTables.Detail([TestTables.TakenSeat(1, "Alice", stack: 0, status: "Seated"), TestTables.FreeSeat(2)], mySeatNumber: 1));
        _api.Setup(api => api.BuyInAsync(TestTables.TableId, It.IsAny<long>(), It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult.Succeeded());
        var page = RenderPage();
        page.WaitForAssertion(() => page.FindAll(".seat-controls").Count.ShouldBe(1));

        page.Find("input.buy-in-amount").Change("150");
        page.Find("button.buy-in").Click();

        _api.Verify(api => api.BuyInAsync(TestTables.TableId, 150, It.IsAny<CancellationToken>()), Times.Once);
        page.FindAll("button.sit-in").Count.ShouldBe(1);
        page.FindAll("button.sit-out").ShouldBeEmpty();
    }

    [Test]
    public void Render_GivenSystemAdmin_HidesSeatAndActionControlsAndShowsNote()
    {
        SignInAs("Root", AiPoker.Web.Authentication.SystemRoles.SystemAdmin);
        var hand = TestTables.Hand(1, TestTables.Options(1, new AvailableAction(PlayerActionType.Fold, 0, 0)), aliceCards: ["As", "Kd"]);
        SetUpTable(TestTables.Detail([TestTables.TakenSeat(1, "Alice"), TestTables.FreeSeat(2)], mySeatNumber: 1, hand: hand));

        var page = RenderPage();

        page.WaitForAssertion(() => page.FindAll(".seat").Count.ShouldBe(6));
        page.Find(".admin-play-note").TextContent.ShouldContain("cannot play");
        page.FindAll(".take-seat").ShouldBeEmpty();
        page.FindAll(".seat-controls").ShouldBeEmpty();
        page.FindAll(".my-turn").ShouldBeEmpty();
        page.FindAll(".watching").ShouldBeEmpty();
    }

    [Test]
    public void Render_GivenNormalUser_ShowsSitHereAndNoAdminNote()
    {
        SignInAs("Ann");
        SetUpTable(TestTables.Detail(TestTables.SixSeatsWithTwoPlayers()));

        var page = RenderPage();

        page.WaitForAssertion(() => page.FindAll(".take-seat").Count.ShouldBe(4));
        page.FindAll(".admin-play-note").ShouldBeEmpty();
    }

    [Test]
    public void Render_GivenRequirementsAndSeatLevels_ShowsThemWithProfileLinks()
    {
        var seat = TestTables.TakenSeat(1, "Alice") with { Level = 6 };
        SetUpTable(TestTables.Detail([seat, TestTables.FreeSeat(2)]) with { Requirements = new TableRequirementsDto(3, null, null, "HumanOnly") });

        var page = RenderPage();

        page.WaitForAssertion(() => page.FindAll(".table-info .table-requirement").Select(part => part.TextContent.Trim('·', ' ', ' '))
            .ShouldBe(["Level 3+", "Humans only"]));
        var link = page.Find("[data-seat='1'] .persona-link");
        link.GetAttribute("href").ShouldBe($"personas/{seat.PersonaId}");
        link.GetAttribute("target").ShouldBe("_blank");
        page.Find("[data-seat='1'] .seat-level").TextContent.ShouldBe("L6");
    }

    private void SetUpTable(TableDetailDto detail)
    {
        _api.Setup(api => api.JoinTableAsync(TestTables.TableId, It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult<TableDetailDto>.Succeeded(detail));
        _api.Setup(api => api.GetTableAsync(TestTables.TableId, It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult<TableDetailDto>.Succeeded(detail));
    }

    private IRenderedComponent<Table> RenderPage()
    {
        return Render<Table>(parameters => parameters.Add(page => page.TableId, TestTables.TableId));
    }
}
