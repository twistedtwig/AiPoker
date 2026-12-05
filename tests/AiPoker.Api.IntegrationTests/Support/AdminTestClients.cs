using Microsoft.Extensions.DependencyInjection;

namespace AiPoker.Api.IntegrationTests.Support;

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
