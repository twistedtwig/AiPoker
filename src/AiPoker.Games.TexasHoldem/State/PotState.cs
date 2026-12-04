namespace AiPoker.Games.TexasHoldem.State;

public sealed class PotState
{
    public long Amount { get; set; }

    public List<int> EligibleSeatNumbers { get; set; } = [];
}
