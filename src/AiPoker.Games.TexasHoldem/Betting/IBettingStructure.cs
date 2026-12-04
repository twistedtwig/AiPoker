namespace AiPoker.Games.TexasHoldem.Betting;

public interface IBettingStructure
{
    /// <summary>The bet/raise-to range ignoring the player's stack, or null when no more raising is allowed.</summary>
    RaiseRange? GetRaiseRange(BettingRoundContext context, long playerMaximumTo);

    /// <summary>
    /// Whether a bet/raise to this amount is a full one: it counts toward the cap and re-opens betting for players
    /// who have already acted. Smaller all-in raises only let those players call or fold.
    /// </summary>
    bool IsFullRaise(BettingRoundContext context, long raiseTo);
}
