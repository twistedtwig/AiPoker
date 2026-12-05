using System.Text.Json;

namespace AiPoker.SampleBot;

/// <summary>
/// Gets client-credentials access tokens and keeps one cached until shortly before it expires, so a bot that runs for
/// hours keeps working after its first token's lifetime (one hour by default).
/// </summary>
public sealed class BotTokenProvider
{
    /// <summary>A token is renewed this long before it expires.</summary>
    public static readonly TimeSpan RenewBeforeExpiry = TimeSpan.FromMinutes(2);

    private readonly HttpClient _tokenClient;
    private readonly BotOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private string? _accessToken;
    private DateTimeOffset _renewAtUtc;

    /// <param name="tokenClient">A client for the token endpoint only; it must not itself add bearer tokens.</param>
    public BotTokenProvider(HttpClient tokenClient, BotOptions options, TimeProvider timeProvider)
    {
        _tokenClient = tokenClient;
        _options = options;
        _timeProvider = timeProvider;
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_accessToken is null || _timeProvider.GetUtcNow() >= _renewAtUtc)
            {
                await RequestTokenAsync(cancellationToken);
            }

            return _accessToken!;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Drops the cached token, e.g. after the API answered 401 because it was revoked.</summary>
    public void Invalidate()
    {
        _accessToken = null;
    }

    private async Task RequestTokenAsync(CancellationToken cancellationToken)
    {
        var response = await _tokenClient.PostAsync("connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret,
            ["scope"] = "aipoker_api",
        }), cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Could not get a token: {body}");
        }

        var root = JsonDocument.Parse(body).RootElement;
        var lifetime = root.TryGetProperty("expires_in", out var expiresIn) ? TimeSpan.FromSeconds(expiresIn.GetInt32()) : TimeSpan.FromMinutes(5);
        var renewAfter = lifetime > RenewBeforeExpiry * 2 ? lifetime - RenewBeforeExpiry : lifetime / 2;
        _accessToken = root.GetProperty("access_token").GetString()!;
        _renewAtUtc = _timeProvider.GetUtcNow() + renewAfter;
    }
}
