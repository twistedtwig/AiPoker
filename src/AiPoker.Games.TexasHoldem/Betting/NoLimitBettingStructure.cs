namespace AiPoker.Games.TexasHoldem.Betting;

public sealed class NoLimitBettingStructure : IBettingStructure
{
    private readonly TexasHoldemSettings _settings;

    public NoLimitBettingStructure(TexasHoldemSettings settings)
    {
        _settings = settings;
    }

    public RaiseRange? GetRaiseRange(BettingRoundContext context, long playerMaximumTo)
    {
        var minimumIncrement = Math.Max(context.LastFullRaiseSize, _settings.BigBlind);
        return new RaiseRange(context.CurrentBet + minimumIncrement, Math.Max(playerMaximumTo, context.CurrentBet + minimumIncrement));
    }

    public bool IsFullRaise(BettingRoundContext context, long raiseTo)
    {
        var minimumIncrement = Math.Max(context.LastFullRaiseSize, _settings.BigBlind);
        return raiseTo - context.CurrentBet >= minimumIncrement;
    }
}
