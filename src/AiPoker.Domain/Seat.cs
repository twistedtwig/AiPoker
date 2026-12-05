namespace AiPoker.Domain;

public class Seat
{
    public Guid Id { get; set; }

    public Guid TableId { get; set; }

    public int SeatNumber { get; set; }

    public Guid? PersonaId { get; set; }

    public Persona? Persona { get; set; }

    public Guid? AccountId { get; set; }

    public long Stack { get; set; }

    public SeatStatus Status { get; set; }

    public bool MustPostEntryBlind { get; set; }

    /// <summary>The player asked to stand up during a hand; they leave once it finishes.</summary>
    public bool LeaveAfterHand { get; set; }

    public bool IsFree => PersonaId is null;

    public void Clear()
    {
        PersonaId = null;
        Persona = null;
        AccountId = null;
        Stack = 0;
        Status = SeatStatus.Empty;
        MustPostEntryBlind = false;
        LeaveAfterHand = false;
    }
}
