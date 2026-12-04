namespace AiPoker.Games.Abstractions;

/// <summary>
/// Who may see an event. Everyone means everyone at the table (seated players and observers), never people outside it.
/// </summary>
public sealed record EventAudience
{
    private EventAudience(int? seatNumber)
    {
        SeatNumber = seatNumber;
    }

    public static EventAudience Everyone { get; } = new((int?)null);

    public int? SeatNumber { get; }

    public bool IsEveryone => SeatNumber is null;

    public static EventAudience Seat(int seatNumber)
    {
        return new EventAudience(seatNumber);
    }

    public bool CanBeSeenBy(int? viewerSeatNumber)
    {
        return IsEveryone || (viewerSeatNumber is not null && viewerSeatNumber == SeatNumber);
    }
}
