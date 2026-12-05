namespace AiPoker.Games.TexasHoldem.Betting;

public sealed class FixedLimitBettingStructure : IBettingStructure
{
    private readonly TexasHoldemSettings _settings;

    public FixedLimitBettingStructure(TexasHoldemSettings settings)
    {
        _settings = settings;
    }

    public long GetBetSize(Street street)
    {
        return street is Street.PreFlop or Street.Flop ? _settings.SmallBet : _settings.BigBet;
    }

    public RaiseRange? GetRaiseRange(BettingRoundContext context, long playerMaximumTo)
    {
        var isCapped = context.BetsThisStreet >= _settings.MaximumBetsPerStreet && context.PlayersInHand > 2;
        if (isCapped)
        {
            return null;
        }

        // One bet above the last full bet or raise. After a short all-in (under half a bet) this completes the bet or
        // raise to its full size rather than adding a whole bet on top of the short amount.
        var raiseTo = context.FullRaiseLevel + GetBetSize(context.Street);
        return new RaiseRange(raiseTo, raiseTo);
    }

    /// <summary>Limit poker half-bet rule: an all-in for at least half a bet counts as a full bet or raise.</summary>
    public bool IsFullRaise(BettingRoundContext context, long raiseTo)
    {
        var increment = raiseTo - context.CurrentBet;
        return increment * 2 >= GetBetSize(context.Street);
    }
}
