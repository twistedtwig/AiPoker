namespace AiPoker.Domain;

/// <summary>
/// One persona's stay at a table, from taking the seat to cashing out. A session with enough hands that ends in profit
/// counts as winning a game.
/// </summary>
public class TableSession
{
    public Guid Id { get; set; }

    public Guid TableId { get; set; }

    public Guid PersonaId { get; set; }

    public Guid AccountId { get; set; }

    public DateTimeOffset SeatedUtc { get; set; }

    public DateTimeOffset? EndedUtc { get; set; }

    public long TotalBoughtIn { get; set; }

    public long CashedOut { get; set; }

    public int HandsPlayed { get; set; }

    /// <summary>Sum of the opponents' average level over the session's hands; divided by <see cref="HandsPlayed"/> when XP is awarded.</summary>
    public double SumOfOpponentAverageLevels { get; set; }

    public bool IsOpen => EndedUtc is null;
}
