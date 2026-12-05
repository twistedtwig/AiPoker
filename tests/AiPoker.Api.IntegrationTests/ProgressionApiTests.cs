using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AiPoker.Api.Hosting;
using AiPoker.Api.IntegrationTests.Support;
using AiPoker.Application.Common;
using AiPoker.Application.Statistics.RebuildPersonaStatistics;
using AiPoker.Application.Tables.EnsureTable;
using AiPoker.Contracts.Accounts;
using AiPoker.Contracts.Admin;
using AiPoker.Contracts.Progression;
using AiPoker.Contracts.Tables;
using AiPoker.Domain;
using AiPoker.Domain.Jobs;
using AiPoker.Domain.Progression;
using AiPoker.Games.Abstractions;
using AiPoker.Games.TexasHoldem;
using AiPoker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AiPoker.Api.IntegrationTests;

public class ProgressionApiTests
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
    public async Task PlayHands_GivenJobsRun_UpdatesTotalsXpProfilesAndLaterThePeriodStatistics()
    {
        var winner = await TestClients.RegisterAndSignInAsync(_factory);
        var loser = await TestClients.RegisterAndSignInAsync(_factory);
        var playersBySeat = await SeatHeadsUpAsync(winner, loser);

        for (var hand = 0; hand < 3; hand++)
        {
            await PlayHandWhereSeatOneNeverFoldsAsync(playersBySeat);
        }

        await _factory.RunBackgroundJobsAsync();

        var winnerPersonaId = (await GetAccountAsync(winner)).Personas.Single().PersonaId;
        var loserPersonaId = (await GetAccountAsync(loser)).Personas.Single().PersonaId;
        var ownProfile = await winner.Client.GetFromJsonAsync<PersonaProfileDto>($"/api/v1/personas/{winnerPersonaId}/profile", TestClients.JsonOptions);
        ownProfile!.IsMine.ShouldBeTrue();
        ownProfile.Xp!.AllTimeXp.ShouldBe(3m);
        ownProfile.Games.ShouldHaveSingleItem().HandsPlayed.ShouldBe(3);
        ownProfile.Games.Single().HandsWon.ShouldBe(3);
        ownProfile.TexasHoldem!.Single(statistics => statistics.Period == "Day").HandsDealt.ShouldBe(0, "the daily roll-up waits for its backoff");

        var othersView = await loser.Client.GetFromJsonAsync<PersonaProfileDto>($"/api/v1/personas/{winnerPersonaId}/profile", TestClients.JsonOptions);
        othersView!.IsMine.ShouldBeFalse();
        othersView.Xp.ShouldBeNull();
        othersView.TexasHoldem.ShouldBeNull();
        othersView.Level.ShouldBe(1);

        var allTime = await GetRankingsAsync(winner.Client, "metric=MostWon&period=AllTime");
        allTime.Items.First().PersonaId.ShouldBe(winnerPersonaId);
        allTime.Items.Single(ranking => ranking.PersonaId == loserPersonaId).NetCredits.ShouldBeLessThan(0);
        (await GetRankingsAsync(winner.Client, "metric=MostWon&period=Day")).Items.ShouldBeEmpty();

        _factory.Clock.Advance(TimeSpan.FromMinutes(6));
        await _factory.RunBackgroundJobsAsync();

        var today = await GetRankingsAsync(winner.Client, "metric=MostWon&period=Day");
        today.Items.Count.ShouldBe(2);
        today.Items.First().PersonaId.ShouldBe(winnerPersonaId);
        var xp = await GetRankingsAsync(winner.Client, "metric=Xp");
        xp.Items.ShouldHaveSingleItem().Value.ShouldBe(3m);
        (await GetRankingsAsync(winner.Client, "metric=Xp&period=Day")).Items.ShouldHaveSingleItem().Value.ShouldBe(3m);
        (await GetRankingsAsync(winner.Client, $"metric=Xp&period=Day&gameTypeId={TexasHoldemGameTypes.FixedLimitId}")).Items.ShouldHaveSingleItem().Value.ShouldBe(3m);
        (await GetRankingsAsync(winner.Client, $"metric=Xp&gameTypeId={TexasHoldemGameTypes.NoLimitId}")).Items.ShouldBeEmpty("no XP was earned at no-limit tables");
        var tomorrow = DateOnly.FromDateTime(_factory.Clock.GetUtcNow().UtcDateTime).AddDays(1);
        (await GetRankingsAsync(winner.Client, $"metric=Xp&period=Day&date={tomorrow:yyyy-MM-dd}")).Items.ShouldBeEmpty("no XP was earned that day");
        (await GetRankingsAsync(winner.Client, "metric=PercentHandsWon")).Items.ShouldBeEmpty("100 hands are needed by default");
        (await GetRankingsAsync(winner.Client, "metric=PercentHandsWon&minimumHands=3")).Items.First().Value.ShouldBe(100m);
        var rolledUp = await winner.Client.GetFromJsonAsync<PersonaProfileDto>($"/api/v1/personas/{winnerPersonaId}/profile", TestClients.JsonOptions);
        var day = rolledUp!.TexasHoldem!.Single(statistics => statistics.Period == "Day");
        day.HandsDealt.ShouldBe(3);
        rolledUp.TexasHoldem!.Single(statistics => statistics.Period == "AllTime").HandsDealt.ShouldBe(3);
    }

    [TestCase(20, false)]
    [TestCase(21, true)]
    public async Task StandUp_GivenSessionLengthAndProfit_AwardsGameWinXpOnlyAfterMoreThanTwentyHands(int hands, bool expectGameWin)
    {
        var winner = await TestClients.RegisterAndSignInAsync(_factory);
        var loser = await TestClients.RegisterAndSignInAsync(_factory);
        var playersBySeat = await SeatHeadsUpAsync(winner, loser);
        for (var hand = 0; hand < hands; hand++)
        {
            await PlayHandWhereSeatOneNeverFoldsAsync(playersBySeat);
        }

        (await winner.Client.PostAsync($"/api/v1/tables/{TableId}/stand-up", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await _factory.RunBackgroundJobsAsync();

        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var winnerPersonaId = (await GetAccountAsync(winner)).Personas.Single().PersonaId;
        var session = await dbContext.TableSessions.AsNoTracking().SingleAsync(existing => existing.PersonaId == winnerPersonaId);
        session.HandsPlayed.ShouldBe(hands);
        session.CashedOut.ShouldBeGreaterThan(session.TotalBoughtIn);
        var gameWins = await dbContext.XpAwards.AsNoTracking().Where(award => award.PersonaId == winnerPersonaId && award.Reason == XpAwardReason.SessionWon).ToListAsync();
        if (expectGameWin)
        {
            gameWins.ShouldHaveSingleItem().Amount.ShouldBe(50m);
        }
        else
        {
            gameWins.ShouldBeEmpty();
        }

        var persona = await dbContext.Personas.AsNoTracking().SingleAsync(existing => existing.Id == winnerPersonaId);
        persona.AllTimeXp.ShouldBe(hands + (expectGameWin ? 50m : 0m));
        (await dbContext.BackgroundJobs.CountAsync(job => job.Status == BackgroundJobStatus.Failed)).ShouldBe(0);
    }

    [Test]
    public async Task RebuildPersonaStatistics_GivenHandStillWaitingForItsJob_CountsEveryHandOnce()
    {
        var winner = await TestClients.RegisterAndSignInAsync(_factory);
        var loser = await TestClients.RegisterAndSignInAsync(_factory);
        var playersBySeat = await SeatHeadsUpAsync(winner, loser);
        for (var hand = 0; hand < 3; hand++)
        {
            await PlayHandWhereSeatOneNeverFoldsAsync(playersBySeat);
        }

        await _factory.RunBackgroundJobsAsync();
        await PlayHandWhereSeatOneNeverFoldsAsync(playersBySeat);
        var winnerPersonaId = (await GetAccountAsync(winner)).Personas.Single().PersonaId;
        using (var scope = _factory.Services.CreateScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>()
                .ExecuteAsync(new RebuildPersonaStatisticsCommand(ActorContext.System, winnerPersonaId));
            result.Success.ShouldBeTrue();
        }

        await _factory.RunBackgroundJobsAsync();

        var profile = await winner.Client.GetFromJsonAsync<PersonaProfileDto>($"/api/v1/personas/{winnerPersonaId}/profile", TestClients.JsonOptions);
        profile!.Games.ShouldHaveSingleItem().HandsPlayed.ShouldBe(4);

        _factory.Clock.Advance(TimeSpan.FromMinutes(6));
        await _factory.RunBackgroundJobsAsync();

        var rolledUp = await winner.Client.GetFromJsonAsync<PersonaProfileDto>($"/api/v1/personas/{winnerPersonaId}/profile", TestClients.JsonOptions);
        rolledUp!.TexasHoldem!.Single(statistics => statistics.Period == "AllTime").HandsDealt.ShouldBe(4);
        rolledUp.TexasHoldem!.Single(statistics => statistics.Period == "Day").HandsDealt.ShouldBe(4);
    }

    [Test]
    public async Task TakeSeat_GivenTableForHumansOnly_RefusesAiAndTheListExplainsWhy()
    {
        var humanOnlyTableId = Guid.NewGuid();
        using (var scope = _factory.Services.CreateScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>().ExecuteAsync(new EnsureTableCommand(
                ActorContext.System,
                humanOnlyTableId,
                "Humans only",
                TexasHoldemGameTypes.FixedLimitId,
                6,
                IsPublic: true,
                IsOpen: true,
                SettingsJson: null,
                MinimumLevel: 1,
                MaximumLevel: 5,
                MinimumAccountCredits: 100,
                AllowedPersonaTypes: AllowedPersonaTypes.HumanOnly));
            result.Success.ShouldBeTrue();
        }

        var owner = await TestClients.RegisterAndSignInAsync(_factory);
        var (_, aiClient, _) = await TestClients.CreateAiPersonaAsync(_factory, owner, "RoboExcluded");

        var aiView = await aiClient.GetFromJsonAsync<List<TableSummaryDto>>("/api/v1/tables", TestClients.JsonOptions);
        var aiTable = aiView!.Single(table => table.TableId == humanOnlyTableId);
        aiTable.CanSit.ShouldBeFalse();
        aiTable.CannotSitReason.ShouldBe("This table is for human players only.");
        aiTable.Requirements.ShouldBe(new TableRequirementsDto(1, 5, 100, "HumanOnly"));
        aiTable.AreaName.ShouldBe("Public");
        var humanView = await owner.Client.GetFromJsonAsync<List<TableSummaryDto>>("/api/v1/tables", TestClients.JsonOptions);
        humanView!.Single(table => table.TableId == humanOnlyTableId).CanSit.ShouldBeTrue();

        var response = await aiClient.PostAsJsonAsync($"/api/v1/tables/{humanOnlyTableId}/seats", new TakeSeatRequest(1));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.Content.ReadAsStringAsync()).ShouldContain("human players only");
        (await owner.Client.PostAsJsonAsync($"/api/v1/tables/{humanOnlyTableId}/seats", new TakeSeatRequest(1))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task SystemAdmin_GivenPlayCommands_IsRefusedButCanBrowseAndChangeOwnPassword()
    {
        var admin = await AdminTestClients.SignInAsAdminAsync(_factory);

        (await admin.Client.GetFromJsonAsync<CurrentActorDto>("/api/v1/accounts/me/actor", TestClients.JsonOptions))!.IsSystemAdmin.ShouldBeTrue();
        (await admin.Client.PostAsync($"/api/v1/tables/{TableId}/join", null)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/seats", new TakeSeatRequest(1))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await admin.Client.PostAsJsonAsync("/api/v1/accounts/me/personas", new CreateAiPersonaRequest("AdminBot"))).StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        var tables = await admin.Client.GetFromJsonAsync<List<TableSummaryDto>>("/api/v1/tables", TestClients.JsonOptions);
        tables!.ShouldAllBe(table => !table.CanSit && table.CannotSitReason == "System administrators cannot play.");
        (await admin.Client.GetAsync("/api/v1/rankings")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await admin.Client.PostAsJsonAsync("/api/v1/accounts/me/password", new ChangePasswordRequest(admin.Password, "Adm1n-changed"))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task AdminArea_GivenSystemAdmin_ListsUsersJobsAndRecurringSchedules()
    {
        var player = await TestClients.RegisterAndSignInAsync(_factory);
        var admin = await AdminTestClients.SignInAsAdminAsync(_factory);

        var accounts = await admin.Client.GetFromJsonAsync<PagedResult<AccountAdminSummaryDto>>($"/api/v1/admin/accounts?search={player.Email}", TestClients.JsonOptions);
        var summary = accounts!.Items.ShouldHaveSingleItem();
        summary.Email.ShouldBe(player.Email);
        summary.CurrentCredits.ShouldBe(2000);
        var everyone = await admin.Client.GetFromJsonAsync<PagedResult<AccountAdminSummaryDto>>("/api/v1/admin/accounts", TestClients.JsonOptions);
        everyone!.Items.Single(account => account.Email == AiPokerApiFactory.AdminEmail).IsSystemAdmin.ShouldBeTrue();

        var detail = await admin.Client.GetFromJsonAsync<AccountAdminDetailDto>($"/api/v1/admin/accounts/{summary.AccountId}", TestClients.JsonOptions);
        detail!.Personas.ShouldHaveSingleItem().Level.ShouldBe(1);
        detail.RecentTransactions.ShouldHaveSingleItem().Type.ShouldBe("Registration");

        var overview = await admin.Client.GetFromJsonAsync<BackgroundJobOverviewDto>("/api/v1/admin/jobs/overview", TestClients.JsonOptions);
        overview!.RecurringJobs.Select(job => job.Name).ShouldBe(["Nightly XP decay", "Purge finished jobs"], ignoreOrder: true);
        (await admin.Client.GetAsync("/api/v1/admin/jobs?status=Failed")).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await player.Client.GetAsync("/api/v1/admin/jobs")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await player.Client.GetAsync("/api/v1/admin/accounts")).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task DisableAccount_GivenSeatedPlayerWithAiPersona_RevokesEverythingAndCashesOutThenEnableRestoresSignIn()
    {
        var victim = await TestClients.RegisterAndSignInAsync(_factory);
        var (credentials, aiClient, _) = await TestClients.CreateAiPersonaAsync(_factory, victim, "RoboDisabled");
        (await victim.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/seats", new TakeSeatRequest(3))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await victim.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/buy-in", new BuyInRequest(100))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var accountId = (await GetAccountAsync(victim)).AccountId;
        var admin = await AdminTestClients.SignInAsAdminAsync(_factory);

        var disable = await admin.Client.PostAsync($"/api/v1/admin/accounts/{accountId}/disable", null);

        disable.StatusCode.ShouldBe(HttpStatusCode.NoContent, await disable.Content.ReadAsStringAsync());
        (await victim.Client.GetAsync("/api/v1/accounts/me")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await aiClient.GetAsync("/api/v1/accounts/me/actor")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await TestClients.RequestClientCredentialsTokenAsync(_factory, credentials.ClientId, credentials.ClientSecret)).StatusCode.ShouldNotBe(HttpStatusCode.OK);
        var signInRefused = false;
        try
        {
            await TestClients.SignInWithAuthorizationCodeAsync(_factory, victim.Email, victim.Password);
        }
        catch (ShouldAssertException)
        {
            signInRefused = true;
        }

        signInRefused.ShouldBeTrue("a disabled account must not be able to sign in");
        var detail = await admin.Client.GetFromJsonAsync<AccountAdminDetailDto>($"/api/v1/admin/accounts/{accountId}", TestClients.JsonOptions);
        detail!.IsDisabled.ShouldBeTrue();
        detail.Seats.ShouldBeEmpty();
        detail.CurrentCredits.ShouldBe(2000);

        (await admin.Client.PostAsync($"/api/v1/admin/accounts/{accountId}/enable", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await TestClients.SignInWithAuthorizationCodeAsync(_factory, victim.Email, victim.Password)).ShouldNotBeNullOrEmpty();
        (await admin.Client.PostAsync($"/api/v1/admin/accounts/{(await GetAccountAsync(admin)).AccountId}/disable", null)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    private async Task<Dictionary<int, TestPlayer>> SeatHeadsUpAsync(TestPlayer seatOne, TestPlayer seatTwo)
    {
        var playersBySeat = new Dictionary<int, TestPlayer> { [1] = seatOne, [2] = seatTwo };
        foreach (var (seatNumber, player) in playersBySeat)
        {
            (await player.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/seats", new TakeSeatRequest(seatNumber))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
            (await player.Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/buy-in", new BuyInRequest(200))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
            (await player.Client.PostAsync($"/api/v1/tables/{TableId}/sit-in", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        return playersBySeat;
    }

    /// <summary>Starts the next hand; seat 1 checks or calls, seat 2 folds whenever it is their turn, so seat 1 wins every hand.</summary>
    private async Task PlayHandWhereSeatOneNeverFoldsAsync(Dictionary<int, TestPlayer> playersBySeat)
    {
        _factory.Clock.Advance(TimeSpan.FromSeconds(5));
        await _factory.RunGameLoopAsync();
        for (var step = 0; step < 20; step++)
        {
            var detail = await playersBySeat[1].Client.GetFromJsonAsync<JsonElement>($"/api/v1/tables/{TableId}", TestClients.JsonOptions);
            var hand = detail.GetProperty("hand");
            if (hand.ValueKind == JsonValueKind.Null || hand.GetProperty("seatToActNumber").ValueKind == JsonValueKind.Null)
            {
                return;
            }

            var seatToAct = hand.GetProperty("seatToActNumber").GetInt32();
            var actionType = PlayerActionType.Fold;
            if (seatToAct == 1)
            {
                var options = hand.GetProperty("myActionOptions").GetProperty("actions").EnumerateArray().Select(option => option.GetProperty("type").GetString()).ToList();
                actionType = options.Contains("Check") ? PlayerActionType.Check : PlayerActionType.Call;
            }

            var response = await playersBySeat[seatToAct].Client.PostAsJsonAsync($"/api/v1/tables/{TableId}/actions", new PlayerActionRequest(actionType), TestClients.JsonOptions);
            response.StatusCode.ShouldBe(HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync());
        }

        throw new InvalidOperationException("The hand did not finish.");
    }

    private static async Task<AccountDto> GetAccountAsync(TestPlayer player)
    {
        return (await player.Client.GetFromJsonAsync<AccountDto>("/api/v1/accounts/me", TestClients.JsonOptions))!;
    }

    private static async Task<RankingListDto> GetRankingsAsync(HttpClient client, string queryString)
    {
        return (await client.GetFromJsonAsync<RankingListDto>($"/api/v1/rankings?{queryString}", TestClients.JsonOptions))!;
    }
}
