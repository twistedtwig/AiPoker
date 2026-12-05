namespace AiPoker.Domain.Progression;

/// <summary>XP earned by a persona on one UTC day. Current XP is the decayed sum of these rows.</summary>
public class PersonaXpDaily
{
    public Guid Id { get; set; }

    public Guid PersonaId { get; set; }

    public DateOnly Day { get; set; }

    public decimal Amount { get; set; }
}
