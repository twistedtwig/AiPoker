namespace AiPoker.Web.Administration;

public static class BackgroundJobStatuses
{
    public const string Scheduled = "Scheduled";
    public const string Running = "Running";
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";

    public static readonly IReadOnlyList<string> All = [Scheduled, Running, Succeeded, Failed, Cancelled];

    public static bool CanRetry(string status)
    {
        return Is(status, Failed) || Is(status, Cancelled);
    }

    public static bool CanCancel(string status)
    {
        return Is(status, Scheduled);
    }

    public static string GetBadgeClass(string status)
    {
        return status switch
        {
            Scheduled => "text-bg-secondary",
            Running => "text-bg-primary",
            Succeeded => "text-bg-success",
            Failed => "text-bg-danger",
            Cancelled => "text-bg-warning",
            _ => "text-bg-light",
        };
    }

    private static bool Is(string status, string expected)
    {
        return string.Equals(status, expected, StringComparison.OrdinalIgnoreCase);
    }
}
