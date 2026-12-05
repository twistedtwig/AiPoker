using System.Text.Json.Serialization;
using AiPoker.Games.Cards;

namespace AiPoker.Games.TexasHoldem.State;

public sealed class HandPlayerState
{
    public int SeatNumber { get; set; }

    public Guid PersonaId { get; set; }

    public long StartingStack { get; set; }

    public long Stack { get; set; }

    public List<Card> HoleCards { get; set; } = [];

    public bool HasFolded { get; set; }

    public long StreetContribution { get; set; }

    public long TotalContribution { get; set; }

    public bool HasActedThisStreet { get; set; }

    /// <summary>The full-raise level when this player last acted; they may raise again only once it has moved on.</summary>
    public long ActedAtFullRaiseLevel { get; set; }

    /// <summary>The bet to match when this player last acted; in no-limit, short raises that add up to a full raise since then re-open betting.</summary>
    public long ActedAtCurrentBet { get; set; }

    public bool HasShownCards { get; set; }

    public long Winnings { get; set; }

    [JsonIgnore]
    public bool IsAllIn => !HasFolded && Stack == 0;

    [JsonIgnore]
    public bool CanAct => !HasFolded && Stack > 0;
}
