namespace AiPoker.Web.Api;

/// <param name="Cards">Only present for the viewer's own seat or for hands shown at showdown.</param>
public sealed record HandPlayerView(
    int SeatNumber,
    Guid PersonaId,
    long Stack,
    long StreetContribution,
    long TotalContribution,
    bool HasFolded,
    bool IsAllIn,
    int CardCount,
    IReadOnlyList<string>? Cards,
    long Winnings);
