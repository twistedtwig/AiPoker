namespace AiPoker.Domain;

public class Table
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public Guid GameTypeId { get; set; }

    public int MinimumPlayers { get; set; }

    public int MaximumSeats { get; set; }

    public bool IsPublic { get; set; }

    public bool IsOpen { get; set; }

    public Guid AreaId { get; set; } = Area.PublicAreaId;

    /// <summary>Loaded with the table by <c>TableWorkflow.GetTableAsync</c>; null when not loaded.</summary>
    public Area? Area { get; set; }

    /// <summary>Lowest persona level allowed to sit, or null for no limit.</summary>
    public int? MinimumLevel { get; set; }

    /// <summary>Highest persona level allowed to sit, or null for no limit.</summary>
    public int? MaximumLevel { get; set; }

    /// <summary>Credits the account must hold to take a seat, or null for no requirement beyond the buy-in.</summary>
    public long? MinimumAccountCredits { get; set; }

    public AllowedPersonaTypes AllowedPersonaTypes { get; set; }

    /// <summary>Game-type specific settings such as blinds and bet sizes, owned by the game engine.</summary>
    public string SettingsJson { get; set; } = "{}";

    public int HandsPlayed { get; set; }

    public int? LastButtonSeatNumber { get; set; }

    public Guid? CurrentHandId { get; set; }

    public DateTimeOffset? NextHandStartsUtc { get; set; }

    public DateTimeOffset CreatedUtc { get; set; }

    /// <summary>Optimistic concurrency token, renewed on every change to the table.</summary>
    public Guid Version { get; set; }

    public List<Seat> Seats { get; set; } = [];

    public void Touch()
    {
        Version = Guid.NewGuid();
    }
}
