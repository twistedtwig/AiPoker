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
