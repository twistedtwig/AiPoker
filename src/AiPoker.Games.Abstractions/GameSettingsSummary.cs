namespace AiPoker.Games.Abstractions;

/// <summary>Headline numbers shown in table lists, e.g. blinds and bet sizes.</summary>
public sealed record GameSettingsSummary(
    string BettingStructure,
    long SmallBlind,
    long BigBlind,
    long MinimumBet,
    long? MaximumBet,
    long MinimumBuyIn,
    long MaximumBuyIn,
    int ActionTimeoutSeconds,
    int DelayBetweenHandsSeconds);
