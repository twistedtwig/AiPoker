namespace AiPoker.Domain;

public enum HandStatus
{
    InProgress = 0,
    Complete = 1,
    Cancelled = 2,
}

public class Hand
{
    public Guid Id { get; set; }

    public Guid TableId { get; set; }

    public int HandNumber { get; set; }

    /// <summary>Complete engine state, including the deck and every hole card. Never sent to clients.</summary>
    public string StateJson { get; set; } = string.Empty;

    public HandStatus Status { get; set; }

    public int? SeatToActNumber { get; set; }

    public DateTimeOffset? ActionDeadlineUtc { get; set; }

    public DateTimeOffset StartedUtc { get; set; }

    public DateTimeOffset? CompletedUtc { get; set; }

    public int ActionCount { get; set; }

    /// <summary>Set once the hand's statistics and XP have been processed, so the job is safe to run twice.</summary>
    public DateTimeOffset? StatisticsProcessedUtc { get; set; }
}
