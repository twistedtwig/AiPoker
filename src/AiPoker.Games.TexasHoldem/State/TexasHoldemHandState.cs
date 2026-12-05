using System.Text.Json.Serialization;
using AiPoker.Games.Cards;

namespace AiPoker.Games.TexasHoldem.State;

/// <summary>
/// Complete server-side state of one hand, including hidden cards. It is persisted between commands and must never be
/// sent to clients directly; use <see cref="TexasHoldemEngine.GetView"/> instead.
/// </summary>
public sealed class TexasHoldemHandState
{
    public Guid HandId { get; set; }

    public int HandNumber { get; set; }

    public TexasHoldemSettings Settings { get; set; } = TexasHoldemSettings.DefaultFixedLimit;

    public List<Card> Deck { get; set; } = [];

    public int DeckPosition { get; set; }

    public List<Card> BurnedCards { get; set; } = [];

    public List<Card> CommunityCards { get; set; } = [];

    public Street Street { get; set; }

    public int ButtonSeatNumber { get; set; }

    public int SmallBlindSeatNumber { get; set; }

    public int BigBlindSeatNumber { get; set; }

    public List<HandPlayerState> Players { get; set; } = [];

    public long CurrentBet { get; set; }

    public long FullRaiseLevel { get; set; }

    public long LastFullRaiseSize { get; set; }

    public int BetsThisStreet { get; set; }

    public int? SeatToActNumber { get; set; }

    public int? LastAggressorSeatNumber { get; set; }

    /// <summary>True when every remaining player was all-in, so the board was run out without betting.</summary>
    public bool WasRunOut { get; set; }

    public List<PotState> Pots { get; set; } = [];

    /// <summary>Every blind and action in order, with the situation each player faced. Used for statistics.</summary>
    public List<TexasHoldemActionRecord> ActionHistory { get; set; } = [];

    [JsonIgnore]
    public bool IsComplete => Street == Street.Complete;

    [JsonIgnore]
    public long PotTotal => Players.Sum(player => player.TotalContribution);

    public HandPlayerState GetPlayer(int seatNumber)
    {
        return Players.FirstOrDefault(player => player.SeatNumber == seatNumber)
            ?? throw new InvalidOperationException($"Seat {seatNumber} is not in this hand.");
    }

    public HandPlayerState? GetPlayerOrDefault(int seatNumber)
    {
        return Players.FirstOrDefault(player => player.SeatNumber == seatNumber);
    }

    /// <summary>Players clockwise starting with the first seat after <paramref name="seatNumber"/>.</summary>
    public IEnumerable<HandPlayerState> FindPlayersClockwiseAfter(int seatNumber)
    {
        var ordered = Players.OrderBy(player => player.SeatNumber).ToList();
        var after = ordered.Where(player => player.SeatNumber > seatNumber);
        var before = ordered.Where(player => player.SeatNumber <= seatNumber);
        return after.Concat(before);
    }
}
