using AiPoker.Games.Abstractions;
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

public sealed record TexasHoldemPotView(long Amount, IReadOnlyList<int> EligibleSeatNumbers);

/// <param name="MyActionOptions">Only present when the viewer is the seat to act.</param>
public sealed record TexasHoldemHandView(
    Guid HandId,
    int HandNumber,
    Street Street,
    int ButtonSeatNumber,
    int SmallBlindSeatNumber,
    int BigBlindSeatNumber,
    IReadOnlyList<Card> CommunityCards,
    long PotTotal,
    long CurrentBet,
    int? SeatToActNumber,
    ActionOptions? MyActionOptions,
    IReadOnlyList<TexasHoldemPlayerView> Players,
    IReadOnlyList<TexasHoldemPotView> Pots,
    bool IsComplete);
