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
