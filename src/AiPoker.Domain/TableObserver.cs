namespace AiPoker.Domain;

/// <summary>A persona that has joined a table and may see its public events. Seated players are always observers too.</summary>
public class TableObserver
{
    public Guid Id { get; set; }

    public Guid TableId { get; set; }

    public Guid PersonaId { get; set; }

    public Guid AccountId { get; set; }

    public DateTimeOffset JoinedUtc { get; set; }
}
