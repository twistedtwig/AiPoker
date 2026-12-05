namespace AiPoker.Games.TexasHoldem.Statistics;

/// <summary>
/// Texas Hold'em statistics as additive counters: an opportunity count and an occurrence count for every percentage.
/// Summing counters gives exactly the same answer as recalculating from raw hands, so day, week, month and year rows
/// can be built from each other without drift.
/// </summary>
public abstract class TexasHoldemCounters
{
    public int HandsDealt { get; set; }

    /// <summary>Voluntarily put chips in pre-flop (call, bet or raise; blinds alone do not count).</summary>
    public int VoluntarilyEntered { get; set; }

    public int SawFlop { get; set; }

    public int SawTurn { get; set; }

    public int SawRiver { get; set; }

    public int WentToShowdown { get; set; }

    public int ActedPreFlop { get; set; }

    public int ActedFlop { get; set; }

    public int ActedTurn { get; set; }

    public int ActedRiver { get; set; }

    public int BetOrRaisedPreFlop { get; set; }

    public int BetOrRaisedFlop { get; set; }

    public int BetOrRaisedTurn { get; set; }

    public int BetOrRaisedRiver { get; set; }

    /// <summary>Decisions made (blinds excluded).</summary>
    public int ActionsTaken { get; set; }

    public int Checks { get; set; }

    public int Folds { get; set; }

    public int FacedRaisePreFlop { get; set; }

    public int FoldedToRaisePreFlop { get; set; }

    public int FacedRaiseFlop { get; set; }

    public int FoldedToRaiseFlop { get; set; }

    public int FacedRaiseTurn { get; set; }

    public int FoldedToRaiseTurn { get; set; }

    public int FacedRaiseRiver { get; set; }

    public int FoldedToRaiseRiver { get; set; }

    /// <summary>Hands where the player called a bet on the turn.</summary>
    public int CalledOnTurn { get; set; }

    /// <summary>Of <see cref="CalledOnTurn"/>: was behind and the pot odds did not justify the call.</summary>
    public int ChasedRiver { get; set; }

    public int HandsWon { get; set; }

    public int WonWithoutShowdown { get; set; }

    /// <summary>Won chips although an opponent who folded would have had the better hand on the full board.</summary>
    public int WonWithoutBestHand { get; set; }

    public long NetChips { get; set; }

    public void Add(TexasHoldemCounters other)
    {
        HandsDealt += other.HandsDealt;
        VoluntarilyEntered += other.VoluntarilyEntered;
        SawFlop += other.SawFlop;
        SawTurn += other.SawTurn;
        SawRiver += other.SawRiver;
        WentToShowdown += other.WentToShowdown;
        ActedPreFlop += other.ActedPreFlop;
        ActedFlop += other.ActedFlop;
        ActedTurn += other.ActedTurn;
        ActedRiver += other.ActedRiver;
        BetOrRaisedPreFlop += other.BetOrRaisedPreFlop;
        BetOrRaisedFlop += other.BetOrRaisedFlop;
        BetOrRaisedTurn += other.BetOrRaisedTurn;
        BetOrRaisedRiver += other.BetOrRaisedRiver;
        ActionsTaken += other.ActionsTaken;
        Checks += other.Checks;
        Folds += other.Folds;
        FacedRaisePreFlop += other.FacedRaisePreFlop;
        FoldedToRaisePreFlop += other.FoldedToRaisePreFlop;
        FacedRaiseFlop += other.FacedRaiseFlop;
        FoldedToRaiseFlop += other.FoldedToRaiseFlop;
        FacedRaiseTurn += other.FacedRaiseTurn;
        FoldedToRaiseTurn += other.FoldedToRaiseTurn;
        FacedRaiseRiver += other.FacedRaiseRiver;
        FoldedToRaiseRiver += other.FoldedToRaiseRiver;
        CalledOnTurn += other.CalledOnTurn;
        ChasedRiver += other.ChasedRiver;
        HandsWon += other.HandsWon;
        WonWithoutShowdown += other.WonWithoutShowdown;
        WonWithoutBestHand += other.WonWithoutBestHand;
        NetChips += other.NetChips;
    }

    public void CopyFrom(TexasHoldemCounters other)
    {
        Reset();
        Add(other);
    }

    public void Reset()
    {
        HandsDealt = 0;
        VoluntarilyEntered = 0;
        SawFlop = 0;
        SawTurn = 0;
        SawRiver = 0;
        WentToShowdown = 0;
        ActedPreFlop = 0;
        ActedFlop = 0;
        ActedTurn = 0;
        ActedRiver = 0;
        BetOrRaisedPreFlop = 0;
        BetOrRaisedFlop = 0;
        BetOrRaisedTurn = 0;
        BetOrRaisedRiver = 0;
        ActionsTaken = 0;
        Checks = 0;
        Folds = 0;
        FacedRaisePreFlop = 0;
        FoldedToRaisePreFlop = 0;
        FacedRaiseFlop = 0;
        FoldedToRaiseFlop = 0;
        FacedRaiseTurn = 0;
        FoldedToRaiseTurn = 0;
        FacedRaiseRiver = 0;
        FoldedToRaiseRiver = 0;
        CalledOnTurn = 0;
        ChasedRiver = 0;
        HandsWon = 0;
        WonWithoutShowdown = 0;
        WonWithoutBestHand = 0;
        NetChips = 0;
    }
}

/// <summary>Counters for a single calculation, not stored.</summary>
public sealed class TexasHoldemCounterSet : TexasHoldemCounters;
