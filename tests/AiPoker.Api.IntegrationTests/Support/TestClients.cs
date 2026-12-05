using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using AiPoker.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.WebUtilities;

namespace AiPoker.Api.IntegrationTests.Support;

public sealed record TestPlayer(string Email, string Name, string Password, string AccessToken, HttpClient Client);

public static partial class TestClients
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static int _counter;

    public static async Task<(string Email, string Name, string Password)> RegisterAsync(AiPokerApiFactory factory, string? email = null)
    {
        var number = Interlocked.Increment(ref _counter);
        var name = $"Player{number:000}";
        email ??= $"player{number}@aipoker.test";
        const string password = "Sup3r-secret!";
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/accounts", new RegisterAccountRequest(email, name, password));
        response.StatusCode.ShouldBe(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (email, name, password);
    }

    public static async Task<TestPlayer> RegisterAndSignInAsync(AiPokerApiFactory factory, string? email = null)
    {
        var (registeredEmail, name, password) = await RegisterAsync(factory, email);
        var token = await SignInWithAuthorizationCodeAsync(factory, registeredEmail, password);
        return new TestPlayer(registeredEmail, name, password, token, CreateApiClient(factory, token));
    }

    public static HttpClient CreateApiClient(AiPokerApiFactory factory, string accessToken)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    /// <summary>Does what the website does: authorize → login page → authorize again → exchange code with PKCE.</summary>
    public static async Task<string> SignInWithAuthorizationCodeAsync(AiPokerApiFactory factory, string email, string password)
    {
        using var browser = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        var verifier = Base64Url(RandomNumberGenerator.GetBytes(32));
        var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var redirectUri = $"{AiPokerApiFactory.WebBaseUrl}/signin-oidc";
        var authorizeUrl = QueryHelpers.AddQueryString("/connect/authorize", new Dictionary<string, string?>
        {
            ["client_id"] = "aipoker-web",
            ["response_type"] = "code",
            ["redirect_uri"] = redirectUri,
            ["scope"] = "openid profile aipoker_api",
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256",
            ["state"] = "test-state",
        });

        var challengeResponse = await browser.GetAsync(authorizeUrl);
        challengeResponse.StatusCode.ShouldBe(HttpStatusCode.Redirect, $"{(int)challengeResponse.StatusCode} {await challengeResponse.Content.ReadAsStringAsync()}");
        var loginUrl = challengeResponse.Headers.Location!.PathAndQuery;

        var loginPage = await browser.GetStringAsync(loginUrl);
        var antiforgeryToken = AntiforgeryRegex().Match(loginPage).Groups[1].Value;
        var returnUrl = QueryHelpers.ParseQuery(new Uri(new Uri("http://localhost"), loginUrl).Query)["ReturnUrl"].ToString();
        var loginResponse = await browser.PostAsync(loginUrl, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            ["ReturnUrl"] = returnUrl,
            ["__RequestVerificationToken"] = antiforgeryToken,
        }));
        loginResponse.StatusCode.ShouldBe(HttpStatusCode.Redirect, await loginResponse.Content.ReadAsStringAsync());

        var codeResponse = await browser.GetAsync(loginResponse.Headers.Location!.ToString());
        codeResponse.StatusCode.ShouldBe(HttpStatusCode.Redirect, await codeResponse.Content.ReadAsStringAsync());
        var code = QueryHelpers.ParseQuery(codeResponse.Headers.Location!.Query)["code"].ToString();
        code.ShouldNotBeNullOrEmpty();

        var tokenResponse = await browser.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = redirectUri,
            ["client_id"] = "aipoker-web",
            ["client_secret"] = AiPokerApiFactory.WebClientSecret,
            ["code_verifier"] = verifier,
        }));
        return await ReadAccessTokenAsync(tokenResponse);
    }

    public static async Task<HttpResponseMessage> RequestClientCredentialsTokenAsync(AiPokerApiFactory factory, string clientId, string clientSecret)
    {
        using var client = factory.CreateClient();
        return await client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = clientId,
            ["client_secret"] = clientSecret,
            ["scope"] = "aipoker_api",
        }));
    }

    public static async Task<(AiPersonaCredentialsDto Credentials, HttpClient Client, string AccessToken)> CreateAiPersonaAsync(AiPokerApiFactory factory, TestPlayer owner, string name)
    {
        var response = await owner.Client.PostAsJsonAsync("/api/v1/accounts/me/personas", new CreateAiPersonaRequest(name));
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        var credentials = (await response.Content.ReadFromJsonAsync<AiPersonaCredentialsDto>(JsonOptions))!;
        var token = await ReadAccessTokenAsync(await RequestClientCredentialsTokenAsync(factory, credentials.ClientId, credentials.ClientSecret));
        return (credentials, CreateApiClient(factory, token), token);
    }

    public static async Task<TableEventListener> ConnectAsync(AiPokerApiFactory factory, string accessToken)
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, GameHubContract.HubPath.TrimStart('/')), options =>
            {
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken);
                options.Transports = Microsoft.AspNetCore.Http.Connections.HttpTransportType.LongPolling;
            })
            .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .Build();
        var listener = new TableEventListener(connection);
        await connection.StartAsync();
        return listener;
    }

    private static async Task<string> ReadAccessTokenAsync(HttpResponseMessage tokenResponse)
    {
        var body = await tokenResponse.Content.ReadAsStringAsync();
        tokenResponse.StatusCode.ShouldBe(HttpStatusCode.OK, body);
        return JsonDocument.Parse(body).RootElement.GetProperty("access_token").GetString()!;
    }

    private static string Base64Url(byte[] bytes)
    {
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryRegex();
}

public sealed class TableEventListener : IAsyncDisposable
{
    private readonly ConcurrentQueue<TableEventEnvelope> _events = new();

    public TableEventListener(HubConnection connection)
    {
        Connection = connection;
        connection.On<TableEventEnvelope>(GameHubContract.TableEvent, envelope => _events.Enqueue(envelope));
    }

    public HubConnection Connection { get; }

    public IReadOnlyList<TableEventEnvelope> Events => _events.ToList();

    public async Task SubscribeAsync(Guid tableId)
    {
        await Connection.InvokeAsync(GameHubContract.SubscribeToTable, tableId);
    }

    public async Task<TableEventEnvelope> WaitForAsync(string eventType, Func<TableEventEnvelope, bool>? predicate = null)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            var match = _events.FirstOrDefault(envelope => envelope.EventType == eventType && (predicate is null || predicate(envelope)));
            if (match is not null)
            {
                return match;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException($"No {eventType} arrived. Received: {string.Join(", ", _events.Select(envelope => envelope.EventType))}");
    }

    public async ValueTask DisposeAsync()
    {
        await Connection.DisposeAsync();
    }
}

public static class AdminTestClients
{
    /// <summary>Registers the configured admin email, re-runs start-up so it gets the SystemAdmin role, and signs in.</summary>
    public static async Task<TestPlayer> SignInAsAdminAsync(AiPokerApiFactory factory)
    {
        var admin = await TestClients.RegisterAndSignInAsync(factory, AiPokerApiFactory.AdminEmail);
        await factory.Services.GetRequiredService<AiPoker.Api.Hosting.DatabaseInitializer>().InitialiseAsync(CancellationToken.None);
        var token = await TestClients.SignInWithAuthorizationCodeAsync(factory, admin.Email, admin.Password);
        return admin with { AccessToken = token, Client = TestClients.CreateApiClient(factory, token) };
    }
}
