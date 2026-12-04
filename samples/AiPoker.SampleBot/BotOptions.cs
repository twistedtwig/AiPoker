namespace AiPoker.SampleBot;

public sealed class BotOptions
{
    public string ApiBaseUrl { get; set; } = "https://localhost:7080";

    /// <summary>The AI persona's id, shown when the persona was created.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Shown once when the persona was created (or its secret rotated). Keep it out of source control.</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>Optional. When empty the bot joins the first open table with a free seat.</summary>
    public Guid? TableId { get; set; }

    public long BuyIn { get; set; } = 100;
}
