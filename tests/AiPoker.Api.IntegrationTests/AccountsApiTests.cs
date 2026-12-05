using System.Net;
using System.Net.Http.Json;
using AiPoker.Api.IntegrationTests.Support;
using AiPoker.Contracts;
using AiPoker.Contracts.Accounts;
using HoH.Architecture.CQRS.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AiPoker.Api.IntegrationTests;

[NonParallelizable]
public class AccountsApiTests
{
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
    public async Task Register_GivenNewAccount_Grants2000CreditsAndOneHumanPersona()
    {
        var player = await TestClients.RegisterAndSignInAsync(_factory);

        var account = await player.Client.GetFromJsonAsync<AccountDto>("/api/v1/accounts/me", TestClients.JsonOptions);

        account!.CurrentCredits.ShouldBe(2000);
        account.TotalCreditsObtained.ShouldBe(2000);
        account.Email.ShouldBe(player.Email);
        account.Personas.ShouldHaveSingleItem().Type.ShouldBe("Human");
    }

    [Test]
    public async Task Register_GivenEmailAlreadyUsed_ReturnsConflict()
    {
        var (email, _, _) = await TestClients.RegisterAsync(_factory);
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/accounts", new RegisterAccountRequest(email, "SomeoneElse", "Sup3r-secret!"));

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [TestCase("not-an-email", "ValidName", "Sup3r-secret!", "email")]
    [TestCase("valid@aipoker.test", "x", "Sup3r-secret!", "displayName")]
    [TestCase("valid@aipoker.test", "ValidName", "short", "password")]
    [TestCase("valid@aipoker.test", "ValidName", "alllowercase1", "password")]
    [TestCase("valid@aipoker.test", "ValidName", "NoDigitsHere", "password")]
    [TestCase("valid@aipoker.test", "ValidName", "ALLUPPER123", "password")]
    public async Task Register_GivenInvalidInput_ReturnsValidationErrors(string email, string name, string password, string expectedProperty)
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/accounts", new RegisterAccountRequest(email, name, password));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ValidationResponse>(TestClients.JsonOptions);
        body!.Errors.Keys.ShouldContain(key => key.Equals(expectedProperty, StringComparison.OrdinalIgnoreCase));
    }

    [TestCase("/api/v1/accounts/me")]
    [TestCase("/api/v1/tables")]
    public async Task Get_GivenNoToken_ReturnsUnauthorized(string url)
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(url);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task Get_GivenMadeUpToken_ReturnsUnauthorized()
    {
        using var client = TestClients.CreateApiClient(_factory, "not-a-real-token");

        var response = await client.GetAsync("/api/v1/accounts/me");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task ClientCredentials_GivenAiPersona_ApiKnowsItIsAnAi()
    {
        var owner = await TestClients.RegisterAndSignInAsync(_factory);

        var (credentials, aiClient, _) = await TestClients.CreateAiPersonaAsync(_factory, owner, "RoboBluff");

        var actor = await aiClient.GetFromJsonAsync<CurrentActorDto>("/api/v1/accounts/me/actor", TestClients.JsonOptions);
        actor!.ActorType.ShouldBe("Ai");
        actor.PersonaId.ShouldBe(credentials.PersonaId);
        var human = await owner.Client.GetFromJsonAsync<CurrentActorDto>("/api/v1/accounts/me/actor", TestClients.JsonOptions);
        human!.ActorType.ShouldBe("Human");
        human.AccountId.ShouldBe(actor.AccountId);
    }

    [Test]
    public async Task ClientCredentials_GivenWrongSecret_IsRejected()
    {
        var owner = await TestClients.RegisterAndSignInAsync(_factory);
        var (credentials, _, _) = await TestClients.CreateAiPersonaAsync(_factory, owner, "RoboWrong");

        var response = await TestClients.RequestClientCredentialsTokenAsync(_factory, credentials.ClientId, "wrong-secret");

        response.StatusCode.ShouldNotBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task RotateSecret_GivenIssuedToken_RevokesItImmediately()
    {
        var owner = await TestClients.RegisterAndSignInAsync(_factory);
        var (credentials, aiClient, _) = await TestClients.CreateAiPersonaAsync(_factory, owner, "RoboRotate");
        (await aiClient.GetAsync("/api/v1/accounts/me/actor")).StatusCode.ShouldBe(HttpStatusCode.OK);

        var rotate = await owner.Client.PostAsync($"/api/v1/accounts/me/personas/{credentials.PersonaId}/secret", null);
        rotate.StatusCode.ShouldBe(HttpStatusCode.OK);

        (await aiClient.GetAsync("/api/v1/accounts/me/actor")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await TestClients.RequestClientCredentialsTokenAsync(_factory, credentials.ClientId, credentials.ClientSecret)).StatusCode.ShouldNotBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task AdminRevoke_GivenAccount_RevokesWebsiteAndAiTokens()
    {
        var admin = await TestClients.RegisterAndSignInAsync(_factory, AiPokerApiFactory.AdminEmail);
        await RestartInitialiserAsync();
        var adminToken = await TestClients.SignInWithAuthorizationCodeAsync(_factory, admin.Email, admin.Password);
        using var adminClient = TestClients.CreateApiClient(_factory, adminToken);
        var victim = await TestClients.RegisterAndSignInAsync(_factory);
        var (_, aiClient, _) = await TestClients.CreateAiPersonaAsync(_factory, victim, "RoboVictim");
        var victimAccount = await victim.Client.GetFromJsonAsync<AccountDto>("/api/v1/accounts/me", TestClients.JsonOptions);

        var response = await adminClient.PostAsync($"/api/v1/admin/accounts/{victimAccount!.AccountId}/revoke-tokens", null);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        (await victim.Client.GetAsync("/api/v1/accounts/me")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await aiClient.GetAsync("/api/v1/accounts/me/actor")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task AdminRevoke_GivenNonAdmin_ReturnsForbidden()
    {
        var player = await TestClients.RegisterAndSignInAsync(_factory);

        var response = await player.Client.PostAsync($"/api/v1/admin/accounts/{Guid.NewGuid()}/revoke-tokens", null);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task ChangePassword_GivenCorrectCurrentPassword_AllowsSignInWithNewPassword()
    {
        var player = await TestClients.RegisterAndSignInAsync(_factory);

        var response = await player.Client.PostAsJsonAsync("/api/v1/accounts/me/password", new ChangePasswordRequest(player.Password, "N3w-password!"));

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await TestClients.SignInWithAuthorizationCodeAsync(_factory, player.Email, "N3w-password!")).ShouldNotBeNullOrEmpty();
    }

    [Test]
    public async Task RefreshToken_GivenRedeemedTwice_StillWorksUntilRevoked()
    {
        var player = await TestClients.RegisterAndSignInAsync(_factory);
        var signIn = await TestClients.RequestAuthorizationCodeTokensAsync(_factory, player.Email, player.Password, "openid profile offline_access aipoker_api");
        signIn.StatusCode.ShouldBe(HttpStatusCode.OK, await signIn.Content.ReadAsStringAsync());
        var refreshToken = (await signIn.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("refresh_token").GetString()!;
        using var client = _factory.CreateClient();

        (await RefreshAsync(client, refreshToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
        _factory.Clock.Advance(TimeSpan.FromMinutes(5));
        (await RefreshAsync(client, refreshToken)).StatusCode.ShouldBe(HttpStatusCode.OK, "refresh tokens are not rotated, so the website can fall back to the one in its cookie");

        var revoke = await client.PostAsync("/connect/revoke", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["token"] = refreshToken,
            ["token_type_hint"] = "refresh_token",
            ["client_id"] = "aipoker-web",
            ["client_secret"] = AiPokerApiFactory.WebClientSecret,
        }));
        revoke.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await RefreshAsync(client, refreshToken)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task ChangePassword_GivenAiPersonaToken_ReturnsForbidden()
    {
        var owner = await TestClients.RegisterAndSignInAsync(_factory);
        var (_, aiClient, _) = await TestClients.CreateAiPersonaAsync(_factory, owner, "RoboPassword");

        var response = await aiClient.PostAsJsonAsync("/api/v1/accounts/me/password", new ChangePasswordRequest(owner.Password, "N3w-password!"));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task Register_GivenPassword_CommandLogRecordsCommandWithPasswordRedacted()
    {
        var (_, _, password) = await TestClients.RegisterAsync(_factory);

        using var scope = _factory.Services.CreateScope();
        var log = await scope.ServiceProvider.GetRequiredService<LoggingDbContext>().Set<LoggingEntity>().AsNoTracking().ToListAsync();

        var registration = log.Single(entry => entry.ItemType!.Contains("RegisterAccountCommand"));
        registration.Success.ShouldBeTrue();
        registration.ItemJson.ShouldNotContain(password);
        registration.ItemJson.ShouldContain(SensitiveDataJsonSerializer.RedactedValue);
        registration.ActorType.ShouldBe("Anonymous");
    }

    private static async Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken)
    {
        return await client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["client_id"] = "aipoker-web",
            ["client_secret"] = AiPokerApiFactory.WebClientSecret,
        }));
    }

    private async Task RestartInitialiserAsync()
    {
        await _factory.Services.GetRequiredService<AiPoker.Api.Hosting.DatabaseInitializer>().InitialiseAsync(CancellationToken.None);
    }
}
