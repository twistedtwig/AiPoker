namespace AiPoker.Api.IntegrationTests.Support;

public sealed record TestPlayer(string Email, string Name, string Password, string AccessToken, HttpClient Client);
