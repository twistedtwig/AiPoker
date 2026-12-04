namespace AiPoker.Games.TexasHoldem;

/// <param name="SmallBet">Fixed limit: bet/raise size pre-flop and on the flop. No limit: ignored.</param>
/// <param name="BigBet">Fixed limit: bet/raise size on the turn and river. No limit: ignored.</param>
/// <param name="MaximumBetsPerStreet">Fixed limit cap (a bet plus raises). Lifted when only two players remain.</param>
public sealed record TexasHoldemSettings(
    BettingStructureType BettingStructure,
    long SmallBlind,
    long BigBlind,
    long SmallBet,
    long BigBet,
    int MaximumBetsPerStreet,
    long MinimumBuyIn,
    long MaximumBuyIn,
    int ActionTimeoutSeconds,
    int DelayBetweenHandsSeconds)
{
    public static TexasHoldemSettings DefaultFixedLimit { get; } = new(
        BettingStructureType.FixedLimit,
        SmallBlind: 1,
        BigBlind: 2,
        SmallBet: 2,
        BigBet: 4,
        MaximumBetsPerStreet: 4,
        MinimumBuyIn: 8,
        MaximumBuyIn: 200,
        ActionTimeoutSeconds: 30,
        DelayBetweenHandsSeconds: 5);

    public static TexasHoldemSettings DefaultNoLimit { get; } = new(
        BettingStructureType.NoLimit,
        SmallBlind: 1,
        BigBlind: 2,
        SmallBet: 0,
        BigBet: 0,
        MaximumBetsPerStreet: 0,
        MinimumBuyIn: 40,
        MaximumBuyIn: 200,
        ActionTimeoutSeconds: 30,
        DelayBetweenHandsSeconds: 5);

    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (SmallBlind <= 0 || BigBlind <= 0)
        {
            errors.Add("Blinds must be greater than zero.");
        }

        if (SmallBlind > BigBlind)
        {
            errors.Add("The small blind cannot be bigger than the big blind.");
        }

        if (BettingStructure == BettingStructureType.FixedLimit)
        {
            if (SmallBet < BigBlind)
            {
                errors.Add("The small bet must be at least the big blind.");
            }

            if (BigBet < SmallBet)
            {
                errors.Add("The big bet must be at least the small bet.");
            }

            if (MaximumBetsPerStreet < 1)
            {
                errors.Add("At least one bet per street must be allowed.");
            }
        }

        if (MinimumBuyIn < BigBlind)
        {
            errors.Add("The minimum buy-in must cover at least the big blind.");
        }

        if (MaximumBuyIn < MinimumBuyIn)
        {
            errors.Add("The maximum buy-in must be at least the minimum buy-in.");
        }

        if (ActionTimeoutSeconds < 5)
        {
            errors.Add("Players must be given at least 5 seconds to act.");
        }

        if (DelayBetweenHandsSeconds < 0)
        {
            errors.Add("The delay between hands cannot be negative.");
        }

        return errors;
    }
}
