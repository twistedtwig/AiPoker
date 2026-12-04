using AiPoker.Games.Abstractions;

namespace AiPoker.Games.TexasHoldem;

public static class TexasHoldemGameTypes
{
    public static readonly Guid FixedLimitId = Guid.Parse("6f0b8a52-3c1e-4c55-9a7e-1d2f0c3b4a01");

    public static readonly Guid NoLimitId = Guid.Parse("6f0b8a52-3c1e-4c55-9a7e-1d2f0c3b4a02");

    public static GameTypeDefinition FixedLimit { get; } = new(
        FixedLimitId,
        "Texas Hold'em (Fixed Limit)",
        GameCategories.Card,
        "Two hole cards each and five shared community cards. Bets and raises are a fixed size: the small bet pre-flop and on the flop, the big bet on the turn and river, capped at four bets per street.",
        MinimumPlayers: 2,
        MaximumPlayers: 10);

    public static GameTypeDefinition NoLimit { get; } = new(
        NoLimitId,
        "Texas Hold'em (No Limit)",
        GameCategories.Card,
        "Two hole cards each and five shared community cards. Bet any amount from the big blind up to your whole stack.",
        MinimumPlayers: 2,
        MaximumPlayers: 10);
}
