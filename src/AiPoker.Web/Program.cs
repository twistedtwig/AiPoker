using AiPoker.Web.Api;
using AiPoker.Web.Authentication;
using AiPoker.Web.Components;
using AiPoker.Web.Realtime;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;

services.AddRazorComponents().AddInteractiveServerComponents();
services.AddSingleton(TimeProvider.System);
services.Configure<AiPokerApiOptions>(builder.Configuration.GetSection(AiPokerApiOptions.SectionName));
services.AddAiPokerAuthentication(builder.Configuration);
services.AddHttpClient<IAiPokerApiClient, AiPokerApiClient>((serviceProvider, client) =>
    client.BaseAddress = serviceProvider.GetRequiredService<IOptions<AiPokerApiOptions>>().Value.GetBaseUri());
services.AddTransient<ITableHubClient, TableHubClient>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapAuthenticationEndpoints();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();

public partial class Program;
