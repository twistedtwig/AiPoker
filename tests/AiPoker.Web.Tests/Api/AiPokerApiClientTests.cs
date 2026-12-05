using System.Net;
using System.Text;
using AiPoker.Contracts.Accounts;
using AiPoker.Contracts.Progression;
using AiPoker.Games.Abstractions;
using AiPoker.Web.Api;
using AiPoker.Web.Authentication;
using AiPoker.Web.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Moq.Protected;

namespace AiPoker.Web.Tests.Api;

public class AiPokerApiClientTests
{
    private Mock<HttpMessageHandler> _handler = null!;
    private Mock<IAccessTokenProvider> _tokenProvider = null!;
    private HttpClient _httpClient = null!;
    private AiPokerApiClient _client = null!;
    private List<HttpRequestMessage> _requests = null!;
    private List<string?> _requestBodies = null!;

    [SetUp]
    public void SetUp()
    {
        _requests = [];
        _requestBodies = [];
        _handler = new Mock<HttpMessageHandler>();
        _tokenProvider = new Mock<IAccessTokenProvider>();
        _tokenProvider.Setup(provider => provider.GetAccessTokenAsync(It.IsAny<CancellationToken>())).ReturnsAsync("access-token-1");
        _httpClient = new HttpClient(_handler.Object) { BaseAddress = new Uri("https://api.test/") };
        _client = new AiPokerApiClient(_httpClient, _tokenProvider.Object, NullLogger<AiPokerApiClient>.Instance);
    }

    [TearDown]
    public void TearDown()
    {
        _httpClient.Dispose();
    }

    [Test]
    public async Task GetTableAsync_GivenSuccess_ReturnsDetailAndSendsBearerToken()
    {
        Respond(HttpStatusCode.OK, """
            {"tableId":"8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0001","name":"Main","gameTypeId":"8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0002","gameTypeName":"Hold'em",
             "minimumPlayers":2,"maximumSeats":6,"isPublic":true,"isOpen":true,
             "gameInfo":{"bettingStructure":"FixedLimit","smallBlind":1,"bigBlind":2,"minimumBet":2,"maximumBet":4,"minimumBuyIn":40,"maximumBuyIn":200,"actionTimeoutSeconds":30,"delayBetweenHandsSeconds":5},
             "seats":[{"seatId":"8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0003","seatNumber":1,"isFree":true,"personaId":null,"personaName":null,"isAi":false,"stack":0,"status":"Empty"}],
             "mySeatNumber":null,"hand":null,"actionDeadlineUtc":null,"nextHandStartsUtc":null}
            """);

        var result = await _client.GetTableAsync(TestTables.TableId);

        result.IsSuccess.ShouldBeTrue();
        result.Value!.Name.ShouldBe("Main");
        result.Value.Seats.ShouldHaveSingleItem().Status.ShouldBe("Empty");
        var request = _requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(HttpMethod.Get);
        request.RequestUri!.AbsoluteUri.ShouldBe($"https://api.test/api/v1/tables/{TestTables.TableId}");
        request.Headers.Authorization!.Scheme.ShouldBe("Bearer");
        request.Headers.Authorization.Parameter.ShouldBe("access-token-1");
    }

    [Test]
    public async Task ActAsync_GivenNoContent_SucceedsAndPostsActionWithEnumAsString()
    {
        Respond(HttpStatusCode.NoContent, null);

        var result = await _client.ActAsync(TestTables.TableId, PlayerActionType.Raise, 8);

        result.IsSuccess.ShouldBeTrue();
        _requests.ShouldHaveSingleItem().RequestUri!.AbsolutePath.ShouldBe($"/api/v1/tables/{TestTables.TableId}/actions");
        _requestBodies.ShouldHaveSingleItem().ShouldBe("""{"actionType":"Raise","amount":8}""");
    }

    [Test]
    public async Task BuyInAsync_GivenValidationError_ReturnsValidationResponseMessages()
    {
        Respond(HttpStatusCode.BadRequest, """{"success":false,"errors":{"Amount":["The buy-in must be between 40 and 200."]}}""");

        var result = await _client.BuyInAsync(TestTables.TableId, 7);

        result.IsSuccess.ShouldBeFalse();
        result.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        result.Validation!.Errors["Amount"].ShouldBe(["The buy-in must be between 40 and 200."]);
        result.FindErrorMessages().ShouldBe(["The buy-in must be between 40 and 200."]);
    }

    [Test]
    public async Task JoinTableAsync_GivenConflictWithValidationBody_ReturnsFailureWithoutValue()
    {
        Respond(HttpStatusCode.Conflict, """{"success":false,"errors":{"general":["The table is closed."]}}""");

        var result = await _client.JoinTableAsync(TestTables.TableId);

        result.IsSuccess.ShouldBeFalse();
        result.Value.ShouldBeNull();
        result.FindErrorMessages().ShouldBe(["The table is closed."]);
    }

    [Test]
    public async Task GetAccountAsync_GivenUnauthorized_ReturnsUnauthorizedResultWithSignInMessage()
    {
        Respond(HttpStatusCode.Unauthorized, null);

        var result = await _client.GetAccountAsync();

        result.IsSuccess.ShouldBeFalse();
        result.IsUnauthorized.ShouldBeTrue();
        result.FindErrorMessages().ShouldHaveSingleItem().ShouldContain("sign in again");
    }

    [Test]
    public async Task GetAccountAsync_GivenNoAccessToken_DoesNotCallApiAndReturnsUnauthorized()
    {
        Respond(HttpStatusCode.OK, "{}");
        _tokenProvider.Setup(provider => provider.GetAccessTokenAsync(It.IsAny<CancellationToken>())).ReturnsAsync((string?)null);

        var result = await _client.GetAccountAsync();

        result.IsUnauthorized.ShouldBeTrue();
        _requests.ShouldBeEmpty();
    }

    [Test]
    public async Task FindRankingsAsync_GivenAnonymousEndpoint_DoesNotSendToken()
    {
        Respond(HttpStatusCode.OK, """
            {"metric":"Xp","period":"Week","periodStart":"2026-03-09","gameTypeId":null,"areaId":null,"minimumHands":50,
             "items":[{"position":1,"personaId":"8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0003","personaName":"RoboBot","isAi":true,"level":4,"value":812.5,
                       "handsPlayed":40,"handsWon":12,"netCredits":120,"largestPotWon":60}]}
            """);

        var result = await _client.FindRankingsAsync(new RankingQuery(RankingMetrics.Xp, RankingPeriods.Week, MinimumLevel: 2));

        result.Value!.PeriodStart.ShouldBe(new DateOnly(2026, 3, 9));
        var ranking = result.Value.Items.ShouldHaveSingleItem();
        ranking.PersonaName.ShouldBe("RoboBot");
        ranking.Level.ShouldBe(4);
        ranking.Value.ShouldBe(812.5m);
        var request = _requests.ShouldHaveSingleItem();
        request.RequestUri!.PathAndQuery.ShouldBe("/api/v1/rankings?metric=Xp&period=Week&minimumLevel=2");
        request.Headers.Authorization.ShouldBeNull();
        _tokenProvider.Verify(provider => provider.GetAccessTokenAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task FindAreasAsync_GivenAreas_ReturnsThemWithoutToken()
    {
        Respond(HttpStatusCode.OK, """[{"areaId":"8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0003","name":"Main hall","type":"Public","earnsXp":true}]""");

        var result = await _client.FindAreasAsync();

        result.Value.ShouldHaveSingleItem().EarnsXp.ShouldBeTrue();
        var request = _requests.ShouldHaveSingleItem();
        request.RequestUri!.AbsolutePath.ShouldBe("/api/v1/areas");
        request.Headers.Authorization.ShouldBeNull();
    }

    [Test]
    public async Task GetPersonaProfileAsync_GivenOtherPersona_ReadsProfileWithoutXp()
    {
        var personaId = Guid.NewGuid();
        Respond(HttpStatusCode.OK, $$"""
            {"personaId":"{{personaId}}","name":"Ann","isAi":false,"level":3,"createdUtc":"2026-01-01T00:00:00Z","isMine":false,"xp":null,
             "badges":[{"badgeId":"8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0004","name":"First win","description":"Won a hand","awardedUtc":"2026-01-02T00:00:00Z"}],
             "games":[],"texasHoldem":null}
            """);

        var result = await _client.GetPersonaProfileAsync(personaId);

        result.Value!.Xp.ShouldBeNull();
        result.Value.Badges.ShouldHaveSingleItem().Name.ShouldBe("First win");
        var request = _requests.ShouldHaveSingleItem();
        request.RequestUri!.AbsolutePath.ShouldBe($"/api/v1/personas/{personaId}/profile");
        request.Headers.Authorization!.Parameter.ShouldBe("access-token-1");
    }

    [Test]
    public async Task FindAdminAccountsAsync_GivenSearch_SendsQueryAndReadsPage()
    {
        Respond(HttpStatusCode.OK, """{"items":[],"page":2,"pageSize":25,"totalCount":30}""");

        var result = await _client.FindAdminAccountsAsync("ann", 2, 25);

        result.Value!.TotalCount.ShouldBe(30);
        _requests.ShouldHaveSingleItem().RequestUri!.PathAndQuery.ShouldBe("/api/v1/admin/accounts?search=ann&page=2&pageSize=25");
    }

    [Test]
    public async Task FindJobsAsync_GivenStatus_SendsQuery()
    {
        Respond(HttpStatusCode.OK, """{"items":[],"page":1,"pageSize":25,"totalCount":0}""");

        await _client.FindJobsAsync("Failed", null, 1, 25);

        _requests.ShouldHaveSingleItem().RequestUri!.PathAndQuery.ShouldBe("/api/v1/admin/jobs?status=Failed&page=1&pageSize=25");
    }

    [TestCase("disable")]
    [TestCase("enable")]
    public async Task DisableOrEnableAccountAsync_GivenAccount_PostsToAdminEndpoint(string action)
    {
        var accountId = Guid.NewGuid();
        Respond(HttpStatusCode.NoContent, null);

        var result = action == "disable" ? await _client.DisableAccountAsync(accountId) : await _client.EnableAccountAsync(accountId);

        result.IsSuccess.ShouldBeTrue();
        var request = _requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(HttpMethod.Post);
        request.RequestUri!.AbsolutePath.ShouldBe($"/api/v1/admin/accounts/{accountId}/{action}");
    }

    [TestCase("retry")]
    [TestCase("cancel")]
    public async Task RetryOrCancelJobAsync_GivenJob_PostsToJobEndpoint(string action)
    {
        var jobId = Guid.NewGuid();
        Respond(HttpStatusCode.NoContent, null);

        var result = action == "retry" ? await _client.RetryJobAsync(jobId) : await _client.CancelJobAsync(jobId);

        result.IsSuccess.ShouldBeTrue();
        var request = _requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(HttpMethod.Post);
        request.RequestUri!.AbsolutePath.ShouldBe($"/api/v1/admin/jobs/{jobId}/{action}");
    }

    [Test]
    public async Task GetJobOverviewAsync_GivenOverview_ReadsCountsAndRecurringJobs()
    {
        Respond(HttpStatusCode.OK, """
            {"scheduled":2,"running":1,"succeeded":10,"failed":3,"cancelled":0,
             "recurringJobs":[{"recurringJobId":"8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0005","name":"Statistics","jobType":"RecalculateStatistics","cronExpression":"*/5 * * * *","isEnabled":true,"nextRunUtc":"2026-01-01T00:05:00Z","lastRunUtc":null,"lastJobId":null}]}
            """);

        var result = await _client.GetJobOverviewAsync();

        result.Value!.Failed.ShouldBe(3);
        result.Value.RecurringJobs.ShouldHaveSingleItem().CronExpression.ShouldBe("*/5 * * * *");
        _requests.ShouldHaveSingleItem().RequestUri!.AbsolutePath.ShouldBe("/api/v1/admin/jobs/overview");
    }

    [Test]
    public async Task GetCurrentActorAsync_GivenAdmin_ReadsIsSystemAdmin()
    {
        Respond(HttpStatusCode.OK, """{"accountId":"8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0006","personaId":"8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0007","personaName":"Admin","actorType":"Human","isSystemAdmin":true}""");

        var result = await _client.GetCurrentActorAsync();

        result.Value!.IsSystemAdmin.ShouldBeTrue();
        _requests.ShouldHaveSingleItem().RequestUri!.AbsolutePath.ShouldBe("/api/v1/accounts/me/actor");
    }

    [Test]
    public async Task GetTableAsync_GivenForbiddenWithoutBody_ReturnsGeneralMessage()
    {
        Respond(HttpStatusCode.Forbidden, null);

        var result = await _client.GetTableAsync(TestTables.TableId);

        result.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        result.FindErrorMessages().ShouldBe(["You are not allowed to do that."]);
    }

    [Test]
    public async Task FindGameTypesAsync_GivenApiUnreachable_ReturnsServiceUnavailable()
    {
        _handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        var result = await _client.FindGameTypesAsync();

        result.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        result.IsSuccess.ShouldBeFalse();
    }

    [Test]
    public async Task RegisterAsync_GivenCreated_SucceedsWithoutToken()
    {
        Respond(HttpStatusCode.Created, """{"accountId":"8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0003"}""");

        var result = await _client.RegisterAsync(new RegisterAccountRequest("ann@example.test", "Ann", "Sup3r-secret!"));

        result.IsSuccess.ShouldBeTrue();
        _requests.ShouldHaveSingleItem().Headers.Authorization.ShouldBeNull();
    }

    [Test]
    public async Task FindOpenTablesAsync_GivenGameType_FiltersByQueryString()
    {
        var gameTypeId = Guid.NewGuid();
        Respond(HttpStatusCode.OK, "[]");

        var result = await _client.FindOpenTablesAsync(gameTypeId);

        result.Value.ShouldBeEmpty();
        _requests.ShouldHaveSingleItem().RequestUri!.Query.ShouldBe($"?gameTypeId={gameTypeId}");
    }

    private void Respond(HttpStatusCode statusCode, string? json)
    {
        _handler.Protected()
            .Setup<Task<HttpResponseMessage>>("SendAsync", ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
            .Returns(async (HttpRequestMessage request, CancellationToken cancellationToken) =>
            {
                _requests.Add(request);
                _requestBodies.Add(request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken));
                var response = new HttpResponseMessage(statusCode);
                if (json is not null)
                {
                    response.Content = new StringContent(json, Encoding.UTF8, "application/json");
                }

                return response;
            });
    }
}
