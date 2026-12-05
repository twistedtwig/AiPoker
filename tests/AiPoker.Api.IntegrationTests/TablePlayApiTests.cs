using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AiPoker.Api.Hosting;
using AiPoker.Api.IntegrationTests.Support;
using AiPoker.Contracts.Accounts;
using AiPoker.Contracts.Progression;
using AiPoker.Contracts.Tables;
using AiPoker.Domain;
using AiPoker.Games.Abstractions;
using AiPoker.Games.TexasHoldem;
using AiPoker.Infrastructure.Persistence;
using HoH.Architecture.CQRS.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AiPoker.Api.IntegrationTests;

[NonParallelizable]
public class TablePlayApiTests
{
    private static readonly Guid TableId = DatabaseInitializer.DefaultTableId;

    private AiPokerApiFactory _factory = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new AiPokerApiFactory();
    }

    [TearDown]
    public void TearDown()
    {
        _factory.Dispose();
    }

    [Test]
    public async Task FindOpenTables_GivenServerStarted_ListsTheDefaultFixedLimitTable()
    {
        var player = await TestClients.RegisterAndSignInAsync(_factory);

        var tables = await player.Client.GetFromJsonAsync<List<TableSummaryDto>>($"/api/v1/tables?gameTypeId={TexasHoldemGameTypes.FixedLimitId}", TestClients.JsonOptions);

        var table = tables.ShouldHaveSingleItem();
        table.TableId.ShouldBe(TableId);
        table.Name.ShouldBe("Texas holdem Limited");
        table.MaximumSeats.ShouldBe(6);
        table.SeatsTaken.ShouldBe(0);
        table.GameInfo.SmallBlind.ShouldBe(1);
        table.GameInfo.MinimumBet.ShouldBe(2);
        table.GameInfo.MaximumBet.ShouldBe(4);
        table.GameInfo.MaximumBuyIn.ShouldBe(200);
    }

    [Test]
    public async Task FindOpenTables_GivenOtherGameType_ReturnsNothing()
    {
        var player = await TestClients.RegisterAndSignInAsync(_factory);

        var tables = await player.Client.GetFromJsonAsync<List<TableSummaryDto>>($"/api/v1/tables?gameTypeId={TexasHoldemGameTypes.NoLimitId}", TestClients.JsonOptions);

        tables.ShouldBeEmpty();
    }

    [Test]
    public async Task GetTable_GivenNotJoined_ReturnsForbidden()
    {
        var player = await TestClients.RegisterAndSignInAsync(_factory);

        var response = await player.Client.GetAsync($"/api/v1/tables/{TableId}");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task Join_GivenOpenTable_ReturnsSeatDetail()
    {
        var player = await TestClients.RegisterAndSignInAsync(_factory);

        var response = await player.Client.PostAsync($"/api/v1/tables/{TableId}/join", null);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var detail = (await response.Content.ReadFromJsonAsync<TableDetailDto>(TestClients.JsonOptions))!;
        detail.Seats.Count.ShouldBe(6);
        detail.Seats.ShouldAllBe(seat => seat.IsFree);
        detail.Seats.Select(seat => seat.SeatNumber).ShouldBe([1, 2, 3, 4, 5, 6]);
        detail.Hand.ShouldBeNull();
    }

    [Test]
    public async Task DeactivatePersona_GivenSeatedAiPersona_StandsItUpAndReturnsItsChips()
    {
        var owner = await TestClients.RegisterAndSignInAsync(_factory);
        var (credentials, aiClient, _) = await TestClients.CreateAiPersonaAsync(_factory, owner, "RoboQuitter");
        await SeatAndBuyInAsync(aiClient, 2, 100);
        (await owner.Client.GetFromJsonAsync<AccountDto>("/api/v1/accounts/me", TestClients.JsonOptions))!.CurrentCredits.ShouldBe(Account.RegistrationCredits - 100);

        (await owner.Client.DeleteAsync($"/api/v1/accounts/me/personas/{credentials.PersonaId}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await owner.Client.GetFromJsonAsync<AccountDto>("/api/v1/accounts/me", TestClients.JsonOptions))!.CurrentCredits.ShouldBe(Account.RegistrationCredits);
        (await owner.Client.PostAsync($"/api/v1/tables/{TableId}/join", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var detail = await owner.Client.GetFromJsonAsync<TableDetailDto>($"/api/v1/tables/{TableId}", TestClients.JsonOptions);
        detail!.Seats.Single(seat => seat.SeatNumber == 2).IsFree.ShouldBeTrue();
    }

    [Test]
    public async Task TakeSeat_GivenSecondPersonaOfSameAccount_ReturnsConflict()
    {
        var owner = await TestClients.RegisterAndSignInAsync(_factory);
        var (_, aiClient, _) = await TestClients.CreateAiPersonaAsync(_factory, owner, "RoboTwin");
        (await owner.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/seats", new TakeSeatRequest(1))).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var response = await aiClient.PostAsJsonAsync($"/api/v1/tables/{TableId}/seats", new TakeSeatRequest(2));

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync()).ShouldContain("one seat per table");
    }

    [Test]
    public async Task TakeSeat_GivenTakenSeat_ReturnsConflict()
    {
        var first = await TestClients.RegisterAndSignInAsync(_factory);
        var second = await TestClients.RegisterAndSignInAsync(_factory);
        await first.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/seats", new TakeSeatRequest(3));

        var response = await second.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/seats", new TakeSeatRequest(3));

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [TestCase(7)]
    [TestCase(201)]
    public async Task BuyIn_GivenAmountOutsideTableLimits_ReturnsBadRequest(long amount)
    {
        var player = await TestClients.RegisterAndSignInAsync(_factory);
        await player.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/seats", new TakeSeatRequest(1));

        var response = await player.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/buy-in", new BuyInRequest(amount));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task BuyIn_GivenValidAmount_MovesCreditsFromAccountToStackWithoutChangingTotalObtained()
    {
        var player = await TestClients.RegisterAndSignInAsync(_factory);
        await player.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/seats", new TakeSeatRequest(1));

        (await player.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/buy-in", new BuyInRequest(150))).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var account = await player.Client.GetFromJsonAsync<AccountDto>("/api/v1/accounts/me", TestClients.JsonOptions);
        account!.CurrentCredits.ShouldBe(1850);
        account.TotalCreditsObtained.ShouldBe(2000);
        var detail = await player.Client.GetFromJsonAsync<TableDetailDto>($"/api/v1/tables/{TableId}", TestClients.JsonOptions);
        detail!.Seats.Single(seat => seat.SeatNumber == 1).Stack.ShouldBe(150);
        detail.MySeatNumber.ShouldBe(1);
    }

    [Test]
    public async Task PlayHand_GivenHumanAndAiSeated_DealsPrivatelyAndOnlyTellsPeopleAtTheTable()
    {
        var human = await TestClients.RegisterAndSignInAsync(_factory);
        var aiOwner = await TestClients.RegisterAndSignInAsync(_factory);
        var (aiCredentials, aiClient, aiToken) = await TestClients.CreateAiPersonaAsync(_factory, aiOwner, "RoboDealer");
        var observer = await TestClients.RegisterAndSignInAsync(_factory);
        var outsider = await TestClients.RegisterAndSignInAsync(_factory);

        await using var humanEvents = await TestClients.ConnectAsync(_factory, human.AccessToken);
        await using var aiEvents = await TestClients.ConnectAsync(_factory, aiToken);
        await using var observerEvents = await TestClients.ConnectAsync(_factory, observer.AccessToken);
        await using var outsiderEvents = await TestClients.ConnectAsync(_factory, outsider.AccessToken);

        await SeatAndBuyInAsync(human.Client, 1, 100);
        await SeatAndBuyInAsync(aiClient, 4, 100);
        (await observer.Client.PostAsync($"/api/v1/tables/{TableId}/join", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
        await humanEvents.SubscribeAsync(TableId);
        await aiEvents.SubscribeAsync(TableId);
        await observerEvents.SubscribeAsync(TableId);
        await Should.ThrowAsync<Exception>(() => outsiderEvents.SubscribeAsync(TableId));

        (await human.Client.PostAsync($"/api/v1/tables/{TableId}/sit-in", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await aiClient.PostAsync($"/api/v1/tables/{TableId}/sit-in", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        _factory.Clock.Advance(TimeSpan.FromSeconds(5));
        await _factory.RunGameLoopAsync();

        await humanEvents.WaitForAsync("HandStartedEvent");
        var humanCards = await humanEvents.WaitForAsync("PrivateHoleCardsEvent");
        var aiCards = await aiEvents.WaitForAsync("PrivateHoleCardsEvent");
        await observerEvents.WaitForAsync("HoleCardsDealtEvent");
        await observerEvents.WaitForAsync("TurnTimerStartedEvent");

        humanCards.Payload.GetProperty("seatNumber").GetInt32().ShouldBe(1);
        aiCards.Payload.GetProperty("seatNumber").GetInt32().ShouldBe(4);
        humanEvents.Events.Where(envelope => envelope.EventType == "PrivateHoleCardsEvent").ShouldAllBe(envelope => envelope.Payload.GetProperty("seatNumber").GetInt32() == 1);
        aiEvents.Events.Where(envelope => envelope.EventType == "PrivateHoleCardsEvent").ShouldAllBe(envelope => envelope.Payload.GetProperty("seatNumber").GetInt32() == 4);
        observerEvents.Events.ShouldNotContain(envelope => envelope.EventType == "PrivateHoleCardsEvent");
        outsiderEvents.Events.ShouldBeEmpty();

        var humanView = await GetHandViewAsync(human.Client);
        humanView.GetProperty("players").EnumerateArray().Single(player => player.GetProperty("seatNumber").GetInt32() == 1)
            .GetProperty("cards").GetArrayLength().ShouldBe(2);
        var aiSeatInHumanView = humanView.GetProperty("players").EnumerateArray().Single(player => player.GetProperty("seatNumber").GetInt32() == 4);
        aiSeatInHumanView.GetProperty("cards").ValueKind.ShouldBe(JsonValueKind.Null);
        aiSeatInHumanView.GetProperty("cardCount").GetInt32().ShouldBe(2);
        (await outsider.Client.GetAsync($"/api/v1/tables/{TableId}")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var seatToAct = humanView.GetProperty("seatToActNumber").GetInt32();
        var actingClient = seatToAct == 1 ? human.Client : aiClient;
        var waitingClient = seatToAct == 1 ? aiClient : human.Client;
        (await waitingClient.PostAsJsonAsync($"/api/v1/tables/{TableId}/actions", new PlayerActionRequest(PlayerActionType.Call), TestClients.JsonOptions))
            .StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await actingClient.PostAsJsonAsync($"/api/v1/tables/{TableId}/actions", new PlayerActionRequest(PlayerActionType.Fold), TestClients.JsonOptions))
            .StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await observerEvents.WaitForAsync("HandCompletedEvent");
        await observerEvents.WaitForAsync("NextHandScheduledEvent");
        await observerEvents.WaitForAsync("PlayerActedEvent", envelope => envelope.Payload.GetProperty("actionType").GetString() == "Fold");

        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var results = await dbContext.HandResults.AsNoTracking().ToListAsync();
        results.Count.ShouldBe(2);
        results.Sum(result => result.NetCredits).ShouldBe(0);
        var action = await dbContext.HandActions.AsNoTracking().SingleAsync();
        action.ActorType.ShouldBe(seatToAct == 1 ? ActorType.Human : ActorType.Ai);

        var log = await scope.ServiceProvider.GetRequiredService<LoggingDbContext>().Set<LoggingEntity>().AsNoTracking().ToListAsync();
        log.ShouldContain(entry => entry.ItemType!.Contains("StartNextHandCommand") && entry.Success);
        log.ShouldContain(entry => entry.ItemType!.Contains("MakePlayerActionCommand") && entry.Success
            && entry.ActorType == (seatToAct == 1 ? "Human" : "Ai"));
        log.ShouldContain(entry => entry.ItemType!.Contains("MakePlayerActionCommand") && !entry.Success);

        await _factory.RunBackgroundJobsAsync();
        var rankings = await human.Client.GetFromJsonAsync<RankingListDto>("/api/v1/rankings", TestClients.JsonOptions);
        rankings!.Items.Count.ShouldBe(2);
        rankings.Items.ShouldContain(ranking => ranking.PersonaId == aiCredentials.PersonaId && ranking.IsAi);
    }

    [Test]
    public async Task Timeout_GivenPlayerDoesNotAct_FoldsAndSitsThemOut()
    {
        var first = await TestClients.RegisterAndSignInAsync(_factory);
        var second = await TestClients.RegisterAndSignInAsync(_factory);
        await SeatAndBuyInAsync(first.Client, 2, 50);
        await SeatAndBuyInAsync(second.Client, 5, 50);
        await first.Client.PostAsync($"/api/v1/tables/{TableId}/sit-in", null);
        await second.Client.PostAsync($"/api/v1/tables/{TableId}/sit-in", null);
        _factory.Clock.Advance(TimeSpan.FromSeconds(5));
        await _factory.RunGameLoopAsync();

        _factory.Clock.Advance(TimeSpan.FromSeconds(31));
        await _factory.RunGameLoopAsync();

        var detail = await first.Client.GetFromJsonAsync<TableDetailDto>($"/api/v1/tables/{TableId}", TestClients.JsonOptions);
        detail!.Hand.ShouldBeNull();
        detail.Seats.Count(seat => seat.Status == "SittingOut").ShouldBe(1);
        using var scope = _factory.Services.CreateScope();
        var action = await scope.ServiceProvider.GetRequiredService<AppDbContext>().HandActions.AsNoTracking().SingleAsync();
        action.WasTimeout.ShouldBeTrue();
        action.ActorType.ShouldBe(ActorType.System);
        action.ActionType.ShouldBe("Fold");
    }

    [Test]
    public async Task StandUp_GivenBetweenHands_ReturnsStackToAccount()
    {
        var player = await TestClients.RegisterAndSignInAsync(_factory);
        await SeatAndBuyInAsync(player.Client, 1, 120);

        (await player.Client.PostAsync($"/api/v1/tables/{TableId}/stand-up", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var account = await player.Client.GetFromJsonAsync<AccountDto>("/api/v1/accounts/me", TestClients.JsonOptions);
        account!.CurrentCredits.ShouldBe(2000);
        var detail = await player.Client.GetFromJsonAsync<TableDetailDto>($"/api/v1/tables/{TableId}", TestClients.JsonOptions);
        detail!.Seats.ShouldAllBe(seat => seat.IsFree);
    }

    [Test]
    public async Task SitIn_GivenNoChips_ReturnsConflict()
    {
        var player = await TestClients.RegisterAndSignInAsync(_factory);
        await player.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/seats", new TakeSeatRequest(1));

        var response = await player.Client.PostAsync($"/api/v1/tables/{TableId}/sit-in", null);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Test]
    public async Task Leave_GivenSubscribedObserver_StopsReceivingTableEvents()
    {
        var observer = await TestClients.RegisterAndSignInAsync(_factory);
        var player = await TestClients.RegisterAndSignInAsync(_factory);
        await using var observerEvents = await TestClients.ConnectAsync(_factory, observer.AccessToken);
        await observer.Client.PostAsync($"/api/v1/tables/{TableId}/join", null);
        await observerEvents.SubscribeAsync(TableId);
        await player.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/seats", new TakeSeatRequest(1));
        await observerEvents.WaitForAsync("SeatTakenEvent");

        (await observer.Client.PostAsync($"/api/v1/tables/{TableId}/leave", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await player.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/buy-in", new BuyInRequest(100));
        await Task.Delay(300);

        observerEvents.Events.ShouldNotContain(envelope => envelope.EventType == "StackChangedEvent");
        (await observer.Client.GetAsync($"/api/v1/tables/{TableId}")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static async Task SeatAndBuyInAsync(HttpClient client, int seatNumber, long amount)
    {
        (await client.PostAsJsonAsync($"/api/v1/tables/{TableId}/seats", new TakeSeatRequest(seatNumber))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await client.PostAsJsonAsync($"/api/v1/tables/{TableId}/buy-in", new BuyInRequest(amount))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private static async Task<JsonElement> GetHandViewAsync(HttpClient client)
    {
        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/v1/tables/{TableId}", TestClients.JsonOptions);
        return detail.GetProperty("hand");
    }
}
