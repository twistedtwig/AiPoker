namespace AiPoker.Games.TexasHoldem.Betting;

/// <summary>Bet or raise amounts expressed as the player's total street contribution after the action.</summary>
public sealed record RaiseRange(long MinimumTo, long MaximumTo);
