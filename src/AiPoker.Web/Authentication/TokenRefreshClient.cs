using System.Text.Json;
using System.Text.Json.Serialization;
using AiPoker.Web.Api;
using Microsoft.Extensions.Options;

namespace AiPoker.Web.Authentication;

public sealed class TokenRefreshClient : ITokenRefreshClient
{
    public const string HttpClientName = "AiPokerTokenEndpoint";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly WebAuthenticationOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TokenRefreshClient> _logger;

    public TokenRefreshClient(
        IHttpClientFactory httpClientFactory,
        IOptions<WebAuthenticationOptions> options,
        TimeProvider timeProvider,
        ILogger<TokenRefreshClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<TokenSet?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var httpClient = _httpClientFactory.CreateClient(HttpClientName);
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret,
        });

        try
        {
            using var response = await httpClient.PostAsync("connect/token", content, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogInformation("The API refused to refresh the access token ({StatusCode}).", (int)response.StatusCode);
                return null;
            }

            var body = await response.Content.ReadFromJsonAsync<TokenResponse>(ApiJson.Options, cancellationToken);
            if (body?.AccessToken is null)
            {
                return null;
            }

            var expiresAtUtc = _timeProvider.GetUtcNow().AddSeconds(body.ExpiresIn ?? 3600);
            return new TokenSet(body.AccessToken, body.RefreshToken ?? refreshToken, expiresAtUtc);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            _logger.LogWarning(exception, "Refreshing the access token failed.");
            return null;
        }
    }

    public async Task<bool> RevokeRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var httpClient = _httpClientFactory.CreateClient(HttpClientName);
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["token"] = refreshToken,
            ["token_type_hint"] = "refresh_token",
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret,
        });

        try
        {
            using var response = await httpClient.PostAsync("connect/revoke", content, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("The API refused to revoke the refresh token ({StatusCode}).", (int)response.StatusCode);
            }

            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "Revoking the refresh token failed.");
            return false;
        }
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("refresh_token")] string? RefreshToken,
        [property: JsonPropertyName("expires_in")] int? ExpiresIn);
}
