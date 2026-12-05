namespace AiPoker.Domain;

/// <summary>
/// One persona's outcome in one finished hand. Derived from the hand's actions when it completes, so it can always be
/// rebuilt; it is the raw fact table statistics and rankings are calculated from.
/// </summary>
public class HandResult
{
    public Guid Id { get; set; }

    public Guid HandId { get; set; }

    public Guid TableId { get; set; }

    public Guid GameTypeId { get; set; }

    public Guid AreaId { get; set; }

    public bool EarnsXp { get; set; }

    public Guid PersonaId { get; set; }

    public Guid AccountId { get; set; }

    public int SeatNumber { get; set; }

    /// <summary>Chips finished with minus chips started with.</summary>
    public long NetCredits { get; set; }

    /// <summary>Chips received from pots.</summary>
    public long AmountWon { get; set; }

    public bool IsWinner { get; set; }

    public long PotTotal { get; set; }

    public int PlayersAtStart { get; set; }

    public int PlayersAtEnd { get; set; }

    /// <summary>The persona's level when the hand was played.</summary>
    public int PersonaLevel { get; set; }

    /// <summary>The average level of the other personas dealt in, used for the XP multiplier.</summary>
    public double OpponentAverageLevel { get; set; }

    /// <summary>When the hand finished.</summary>
    public DateTimeOffset CreatedUtc { get; set; }

    /// <summary>False until the persona's period statistics include this hand.</summary>
    public bool IsRolledUp { get; set; }
}
