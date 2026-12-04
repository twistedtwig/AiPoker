namespace AiPoker.Web.Tables;

public static class Countdown
{
    /// <summary>Whole seconds left until the deadline (rounded up), never negative; null without a deadline.</summary>
    public static int? GetSecondsRemaining(DateTimeOffset? deadlineUtc, DateTimeOffset now)
    {
        if (deadlineUtc is null)
        {
            return null;
        }

        var remaining = deadlineUtc.Value - now;
        return remaining <= TimeSpan.Zero ? 0 : (int)Math.Ceiling(remaining.TotalSeconds);
    }
}
