using AiPoker.SampleBot;
using Microsoft.Extensions.Configuration;

var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: true)
    .AddUserSecrets<BotOptions>(optional: true)
    .AddEnvironmentVariables("AIPOKER_")
    .AddCommandLine(args)
    .Build();

var options = configuration.GetSection("Bot").Get<BotOptions>() ?? new BotOptions();
if (string.IsNullOrWhiteSpace(options.ClientId) || string.IsNullOrWhiteSpace(options.ClientSecret))
{
    Console.Error.WriteLine("Set Bot:ClientId and Bot:ClientSecret (create an AI persona on the website's account page).");
    return 1;
}

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

await using var bot = new PokerBot(options);
await bot.RunAsync(cancellation.Token);
return 0;
