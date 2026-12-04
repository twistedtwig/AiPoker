namespace AiPoker.Games.TexasHoldem.Betting;

public static class BettingStructureFactory
{
    public static IBettingStructure Create(TexasHoldemSettings settings)
    {
        return settings.BettingStructure switch
        {
            BettingStructureType.FixedLimit => new FixedLimitBettingStructure(settings),
            BettingStructureType.NoLimit => new NoLimitBettingStructure(settings),
            _ => throw new ArgumentOutOfRangeException(nameof(settings), settings.BettingStructure, "Unknown betting structure."),
        };
    }
}
