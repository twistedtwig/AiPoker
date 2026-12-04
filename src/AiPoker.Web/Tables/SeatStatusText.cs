namespace AiPoker.Web.Tables;

public static class SeatStatusText
{
    public static string Describe(string? status)
    {
        return status switch
        {
            "Playing" => "playing",
            "SittingOut" => "sitting out",
            "Seated" => "seated",
            "Empty" => "empty",
            null or "" => "unknown",
            _ => status.ToLowerInvariant(),
        };
    }
}
