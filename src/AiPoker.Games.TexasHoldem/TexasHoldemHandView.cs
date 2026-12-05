using AiPoker.Games.Abstractions;
using AiPoker.Games.Cards;

namespace AiPoker.Games.TexasHoldem;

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
