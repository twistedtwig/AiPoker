using System.Net;
using System.Net.Http.Headers;

namespace AiPoker.SampleBot;

/// <summary>
/// Adds a current access token to every API request and, after a 401 (expired or revoked token), retries once with a
/// fresh one. The bot only sends empty or JSON bodies, which can be sent twice.
/// </summary>
public sealed class BearerTokenHandler : DelegatingHandler
{
    private readonly BotTokenProvider _tokenProvider;

    public BearerTokenHandler(BotTokenProvider tokenProvider, HttpMessageHandler innerHandler)
        : base(innerHandler)
    {
        _tokenProvider = tokenProvider;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await _tokenProvider.GetAccessTokenAsync(cancellationToken));
        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        response.Dispose();
        _tokenProvider.Invalidate();
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await _tokenProvider.GetAccessTokenAsync(cancellationToken));
        return await base.SendAsync(request, cancellationToken);
    }
}
