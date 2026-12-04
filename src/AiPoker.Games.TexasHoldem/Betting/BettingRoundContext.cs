namespace AiPoker.Games.TexasHoldem.Betting;

/// <param name="CurrentBet">The highest street contribution so far.</param>
/// <param name="LastFullRaiseSize">Size of the last full bet or raise this street (big blind pre-flop).</param>
/// <param name="BetsThisStreet">Full bets and raises made this street; the big blind counts as the first pre-flop.</param>
/// <param name="PlayersInHand">Players who have not folded.</param>
public sealed record BettingRoundContext(
    Street Street,
    long CurrentBet,
    long LastFullRaiseSize,
    int BetsThisStreet,
    int PlayersInHand);

/// <summary>Bet or raise amounts expressed as the player's total street contribution after the action.</summary>
public sealed record RaiseRange(long MinimumTo, long MaximumTo);
