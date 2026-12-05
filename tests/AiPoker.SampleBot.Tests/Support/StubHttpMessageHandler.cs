using System.Net;

namespace AiPoker.SampleBot.Tests.Support;

/// <summary>Answers requests from a function and records them.</summary>
public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, int, HttpResponseMessage> _respond;

    public StubHttpMessageHandler(Func<HttpRequestMessage, int, HttpResponseMessage> respond)
    {
        _respond = respond;
    }

    public List<(string Path, string? Authorization)> Requests { get; } = [];

    public static HttpResponseMessage Token(string accessToken, int expiresInSeconds)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent($$"""{"access_token":"{{accessToken}}","token_type":"Bearer","expires_in":{{expiresInSeconds}}}"""),
        };
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add((request.RequestUri!.AbsolutePath, request.Headers.Authorization?.Parameter));
        return Task.FromResult(_respond(request, Requests.Count));
    }
}
