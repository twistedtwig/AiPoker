using AiPoker.Games.Cards;

namespace AiPoker.Games.TexasHoldem;

/// <param name="Cards">Only present for the viewer's own seat, or for hands shown at showdown.</param>
public sealed record TexasHoldemPlayerView(
    int SeatNumber,
    Guid PersonaId,
    long Stack,
    long StreetContribution,
    long TotalContribution,
    bool HasFolded,
    bool IsAllIn,
    int CardCount,
    IReadOnlyList<Card>? Cards,
    long Winnings);
