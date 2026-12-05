namespace AiPoker.Games.TexasHoldem.State;

public enum TexasHoldemActionKind
{
    SmallBlind = 0,
    BigBlind = 1,
    EntryBlind = 2,
    Fold = 3,
    Check = 4,
    Call = 5,
    Bet = 6,
    Raise = 7,
}

/// <summary>
/// One entry in a hand's history, with the situation the player faced when they acted. Statistics are calculated from
/// this history after the hand, so nothing has to be worked out while the hand is being played.
/// </summary>
/// <param name="AmountAdded">Chips put in by this action.</param>
/// <param name="AmountToCallBefore">What the player needed to add to call when they acted.</param>
/// <param name="CurrentBetBefore">The street's highest contribution when they acted.</param>
/// <param name="PotBefore">All chips in the pot (every street) when they acted.</param>
/// <param name="BetsThisStreetBefore">Full bets/raises made this street before the action (pre-flop the big blind counts as one).</param>
public sealed record TexasHoldemActionRecord(
    Street Street,
    int SeatNumber,
    TexasHoldemActionKind Kind,
    long AmountAdded,
    long AmountToCallBefore,
    long CurrentBetBefore,
    long PotBefore,
    int BetsThisStreetBefore,
    bool WasTimeout)
{
    public bool IsVoluntary => Kind is TexasHoldemActionKind.Call or TexasHoldemActionKind.Bet or TexasHoldemActionKind.Raise;

    public bool IsAggressive => Kind is TexasHoldemActionKind.Bet or TexasHoldemActionKind.Raise;

    public bool IsBlind => Kind is TexasHoldemActionKind.SmallBlind or TexasHoldemActionKind.BigBlind or TexasHoldemActionKind.EntryBlind;
}
