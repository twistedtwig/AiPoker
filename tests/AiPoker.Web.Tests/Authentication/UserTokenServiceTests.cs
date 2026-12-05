using AiPoker.Web.Authentication;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace AiPoker.Web.Tests.Authentication;

public class UserTokenServiceTests
{
    private const string SessionKey = "session-1";

    private FakeTimeProvider _timeProvider = null!;
    private DistributedTokenSessionStore _store = null!;
    private Mock<ITokenRefreshClient> _refreshClient = null!;
    private UserTokenService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        _store = new DistributedTokenSessionStore(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())));
        _refreshClient = new Mock<ITokenRefreshClient>();
        _service = new UserTokenService(_store, _refreshClient.Object, _timeProvider);
    }

    [Test]
    public async Task GetAccessTokenAsync_GivenUnknownSession_ReturnsNull()
    {
        (await _service.GetAccessTokenAsync("unknown", CancellationToken.None)).ShouldBeNull();
    }

    [Test]
    public async Task GetAccessTokenAsync_GivenValidToken_ReturnsItWithoutRefreshing()
    {
        await _service.CaptureAsync(SessionKey, new TokenSet("access-1", "refresh-1", _timeProvider.GetUtcNow().AddHours(1)), CancellationToken.None);

        (await _service.GetAccessTokenAsync(SessionKey, CancellationToken.None)).ShouldBe("access-1");
        _refreshClient.Verify(client => client.RefreshAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task GetAccessTokenAsync_GivenExpiringToken_RefreshesAndStoresRotatedTokens()
    {
        await _service.CaptureAsync(SessionKey, new TokenSet("access-1", "refresh-1", _timeProvider.GetUtcNow().AddMinutes(1)), CancellationToken.None);
        _refreshClient.Setup(client => client.RefreshAsync("refresh-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TokenSet("access-2", "refresh-2", _timeProvider.GetUtcNow().AddHours(1)));

        var accessToken = await _service.GetAccessTokenAsync(SessionKey, CancellationToken.None);

        accessToken.ShouldBe("access-2");
        (await _store.GetAsync(SessionKey, CancellationToken.None))!.RefreshToken.ShouldBe("refresh-2");
    }

    [Test]
    public async Task GetAccessTokenAsync_GivenConcurrentCallsWithExpiredToken_RefreshesOnce()
    {
        await _service.CaptureAsync(SessionKey, new TokenSet("access-1", "refresh-1", _timeProvider.GetUtcNow().AddMinutes(-5)), CancellationToken.None);
        var release = new TaskCompletionSource<TokenSet?>();
        _refreshClient.Setup(client => client.RefreshAsync("refresh-1", It.IsAny<CancellationToken>())).Returns(release.Task);

        var first = _service.GetAccessTokenAsync(SessionKey, CancellationToken.None);
        var second = _service.GetAccessTokenAsync(SessionKey, CancellationToken.None);
        release.SetResult(new TokenSet("access-2", "refresh-2", _timeProvider.GetUtcNow().AddHours(1)));

        (await Task.WhenAll(first, second)).ShouldBe(["access-2", "access-2"]);
        _refreshClient.Verify(client => client.RefreshAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GetAccessTokenAsync_GivenRefreshRefused_ReturnsNullAndRequiresSignIn()
    {
        await _service.CaptureAsync(SessionKey, new TokenSet("access-1", "refresh-1", _timeProvider.GetUtcNow().AddMinutes(-5)), CancellationToken.None);
        _refreshClient.Setup(client => client.RefreshAsync("refresh-1", It.IsAny<CancellationToken>())).ReturnsAsync((TokenSet?)null);

        (await _service.GetAccessTokenAsync(SessionKey, CancellationToken.None)).ShouldBeNull();
        (await _store.GetAsync(SessionKey, CancellationToken.None))!.RequiresSignIn.ShouldBeTrue();
    }

    [Test]
    public async Task CaptureAsync_GivenSessionAlreadyRefreshed_KeepsNewerTokensInsteadOfCookieTokens()
    {
        await _store.SetAsync(SessionKey, new TokenSet("access-2", "refresh-2", _timeProvider.GetUtcNow().AddHours(1)), CancellationToken.None);

        var tokens = await _service.CaptureAsync(SessionKey, new TokenSet("access-1", "refresh-1", _timeProvider.GetUtcNow().AddMinutes(-30)), CancellationToken.None);

        tokens.AccessToken.ShouldBe("access-2");
        (await _service.GetAccessTokenAsync(SessionKey, CancellationToken.None)).ShouldBe("access-2");
    }

    [Test]
    public async Task SignOutAsync_GivenStoredSession_RevokesItsRefreshTokenAndForgetsIt()
    {
        await _service.CaptureAsync(SessionKey, new TokenSet("access-1", "refresh-stored", _timeProvider.GetUtcNow().AddHours(1)), CancellationToken.None);

        await _service.SignOutAsync(SessionKey, "refresh-cookie", CancellationToken.None);

        _refreshClient.Verify(client => client.RevokeRefreshTokenAsync("refresh-stored", It.IsAny<CancellationToken>()), Times.Once);
        (await _service.GetAccessTokenAsync(SessionKey, CancellationToken.None)).ShouldBeNull();
    }

    [Test]
    public async Task SignOutAsync_GivenStoreLostTheSession_RevokesTheCookiesRefreshToken()
    {
        await _service.SignOutAsync(SessionKey, "refresh-cookie", CancellationToken.None);

        _refreshClient.Verify(client => client.RevokeRefreshTokenAsync("refresh-cookie", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task EndSessionAsync_GivenSession_ForgetsTokens()
    {
        await _service.CaptureAsync(SessionKey, new TokenSet("access-1", "refresh-1", _timeProvider.GetUtcNow().AddHours(1)), CancellationToken.None);

        await _service.EndSessionAsync(SessionKey, CancellationToken.None);

        (await _service.GetAccessTokenAsync(SessionKey, CancellationToken.None)).ShouldBeNull();
    }
}
