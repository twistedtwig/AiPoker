using System.Net;
using AiPoker.SampleBot.Tests.Support;
using Microsoft.Extensions.Time.Testing;

namespace AiPoker.SampleBot.Tests;

public class BotTokenProviderTests
{
    private static readonly BotOptions Options = new() { ClientId = "bot", ClientSecret = "secret" };

    [Test]
    public async Task GetAccessTokenAsync_GivenTokenStillFresh_ReusesIt()
    {
        var clock = new FakeTimeProvider();
        var tokens = new StubHttpMessageHandler((_, count) => StubHttpMessageHandler.Token($"token-{count}", 3600));
        var provider = CreateProvider(tokens, clock);

        var first = await provider.GetAccessTokenAsync(CancellationToken.None);
        clock.Advance(TimeSpan.FromMinutes(50));
        var second = await provider.GetAccessTokenAsync(CancellationToken.None);

        first.ShouldBe("token-1");
        second.ShouldBe("token-1");
        tokens.Requests.Count.ShouldBe(1);
    }

    [Test]
    public async Task GetAccessTokenAsync_GivenTokenAboutToExpire_GetsANewOne()
    {
        var clock = new FakeTimeProvider();
        var tokens = new StubHttpMessageHandler((_, count) => StubHttpMessageHandler.Token($"token-{count}", 3600));
        var provider = CreateProvider(tokens, clock);
        await provider.GetAccessTokenAsync(CancellationToken.None);

        clock.Advance(TimeSpan.FromMinutes(59));

        (await provider.GetAccessTokenAsync(CancellationToken.None)).ShouldBe("token-2");
    }

    [Test]
    public async Task SendAsync_GivenApiAnswers401_RetriesOnceWithAFreshToken()
    {
        var clock = new FakeTimeProvider();
        var tokens = new StubHttpMessageHandler((_, count) => StubHttpMessageHandler.Token($"token-{count}", 3600));
        var api = new StubHttpMessageHandler((request, _) => request.Headers.Authorization!.Parameter == "token-1"
            ? new HttpResponseMessage(HttpStatusCode.Unauthorized)
            : new HttpResponseMessage(HttpStatusCode.OK));
        using var client = new HttpClient(new BearerTokenHandler(CreateProvider(tokens, clock), api)) { BaseAddress = new Uri("https://api.test") };

        var response = await client.GetAsync("api/v1/tables");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        api.Requests.Select(request => request.Authorization).ShouldBe(["token-1", "token-2"]);
    }

    private static BotTokenProvider CreateProvider(StubHttpMessageHandler tokens, TimeProvider clock)
    {
        return new BotTokenProvider(new HttpClient(tokens) { BaseAddress = new Uri("https://api.test") }, Options, clock);
    }
}
