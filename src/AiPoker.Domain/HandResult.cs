namespace AiPoker.Domain;

/// <summary>Net chips won or lost by a persona in one hand. Feeds the rankings.</summary>
public class HandResult
{
    public Guid Id { get; set; }

    public Guid HandId { get; set; }

    public Guid TableId { get; set; }

    public Guid PersonaId { get; set; }

    public Guid AccountId { get; set; }

    public long NetCredits { get; set; }

    public DateTimeOffset CreatedUtc { get; set; }
}
