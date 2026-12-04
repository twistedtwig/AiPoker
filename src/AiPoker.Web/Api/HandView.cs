using AiPoker.Games.Abstractions;

namespace AiPoker.Web.Api;

/// <summary>The hand inside <c>TableDetailDto.Hand</c> as the signed-in persona is allowed to see it.</summary>
public sealed record HandView(
    Guid HandId,
    int HandNumber,
    string Street,
    int ButtonSeatNumber,
    int SmallBlindSeatNumber,
    int BigBlindSeatNumber,
    IReadOnlyList<string>? CommunityCards,
    long PotTotal,
    long CurrentBet,
    int? SeatToActNumber,
    ActionOptions? MyActionOptions,
    IReadOnlyList<HandPlayerView>? Players,
    IReadOnlyList<HandPotView>? Pots,
    bool IsComplete)
{
    public HandPlayerView? GetPlayer(int seatNumber)
    {
        return Players?.FirstOrDefault(player => player.SeatNumber == seatNumber);
    }
}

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

public sealed record HandPotView(long Amount, IReadOnlyList<int>? EligibleSeatNumbers);
