namespace AiPoker.Games.TexasHoldem.Statistics;

/// <summary>One persona's Hold'em counters for one hand: the raw facts the period rows are summed from.</summary>
public class TexasHoldemHandFact : TexasHoldemCounters
{
    public Guid Id { get; set; }

    public Guid HandId { get; set; }

    public Guid PersonaId { get; set; }

    public Guid GameTypeId { get; set; }

    public Guid AreaId { get; set; }

    public DateTimeOffset CompletedUtc { get; set; }

    /// <summary>The UTC day the hand finished, stored so a day's facts can be found with an index.</summary>
    public DateOnly Day { get; set; }

    public bool IsRolledUp { get; set; }
}
