namespace AiPoker.Games.TexasHoldem;

public sealed record TexasHoldemPotView(long Amount, IReadOnlyList<int> EligibleSeatNumbers);
