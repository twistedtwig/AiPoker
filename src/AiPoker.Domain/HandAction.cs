namespace AiPoker.Domain;

public class HandAction
{
    public Guid Id { get; set; }

    public Guid HandId { get; set; }

    public int SequenceNumber { get; set; }

    public int SeatNumber { get; set; }

    public Guid PersonaId { get; set; }

    public ActorType ActorType { get; set; }

    public string ActionType { get; set; } = string.Empty;

    public long Amount { get; set; }

    public bool WasTimeout { get; set; }

    public DateTimeOffset CreatedUtc { get; set; }
}
