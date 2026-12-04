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

    public ActorType ActorType => Type == PersonaType.Ai ? ActorType.Ai : ActorType.Human;
}
