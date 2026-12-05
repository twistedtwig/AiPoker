namespace AiPoker.Domain.Progression;

public enum XpAwardReason
{
    HandWon = 0,
    SessionWon = 1,
}

/// <summary>The raw XP ledger. Everything else about XP (daily totals, current XP, level) is derived from these rows.</summary>
public class XpAward
{
    public Guid Id { get; set; }

    public Guid PersonaId { get; set; }

    public XpAwardReason Reason { get; set; }

    /// <summary>The hand or session that earned the XP.</summary>
    public Guid SourceId { get; set; }

    public int BaseAmount { get; set; }

    public decimal Multiplier { get; set; }

    public decimal Amount { get; set; }

    public int PersonaLevel { get; set; }

    public double OpponentAverageLevel { get; set; }

    public int RuleVersion { get; set; }

    public DateTimeOffset AwardedUtc { get; set; }
}
