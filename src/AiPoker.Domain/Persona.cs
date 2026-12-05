namespace AiPoker.Domain;

public enum PersonaType
{
    Human = 0,
    Ai = 1,
}

/// <summary>
/// An identity that plays. Each account has exactly one human persona (used by the website) and any number of AI
/// personas (used through the API). An account may only have one persona seated at a table.
/// </summary>
public class Persona
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public string Name { get; set; } = string.Empty;

    public PersonaType Type { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedUtc { get; set; }

    /// <summary>Starts at 1 and follows <see cref="CurrentXp"/>, so it can drop when XP decays.</summary>
    public int Level { get; set; } = 1;

    /// <summary>XP with older awards decayed: 100% today, falling to 0% at a year old.</summary>
    public decimal CurrentXp { get; set; }

    /// <summary>Every XP point ever earned, never decayed.</summary>
    public decimal AllTimeXp { get; set; }

    /// <summary>Concurrency token, renewed on every save, so two jobs cannot both add XP from the same starting value.</summary>
    public Guid Version { get; set; }

    public ActorType ActorType => Type == PersonaType.Ai ? ActorType.Ai : ActorType.Human;
}
