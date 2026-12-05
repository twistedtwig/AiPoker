namespace AiPoker.Games.Abstractions;

/// <summary>
/// A game-agnostic engine contract. Engines are pure: all state goes in and comes out as JSON so the host can
/// persist it after every command and nothing has to live in memory between commands.
/// </summary>
public interface ICardGameEngine
{
    GameTypeDefinition Definition { get; }

    string CreateDefaultSettingsJson();

    IReadOnlyList<string> ValidateSettings(string settingsJson);

    GameSettingsSummary GetSettingsSummary(string settingsJson);

    GameStartResult StartHand(GameStartRequest request);

    GameStepResult ApplyAction(string stateJson, PlayerAction action);

    /// <summary>Applies the default action for the seat to act when their time runs out.</summary>
    GameStepResult ApplyTimeout(string stateJson);

    GameSnapshot GetSnapshot(string stateJson);

    /// <summary>The hand as seen by a seat (or an observer when null). Never includes hidden information.</summary>
    object GetView(string stateJson, int? viewerSeatNumber);

    /// <summary>Who played, who won what and the pot size, for a finished hand.</summary>
    GameHandSummary SummariseHand(string stateJson);
}

public sealed record GameSeat(int SeatNumber, Guid PersonaId, long Stack, bool MustPostEntryBlind);

public sealed record GameStartRequest(
    Guid HandId,
    int HandNumber,
    string SettingsJson,
    IReadOnlyList<GameSeat> Seats,
    int? PreviousButtonSeatNumber);

public sealed record GameStartResult(bool Success, string? Error, string? StateJson, IReadOnlyList<GameEvent> Events)
{
    public static GameStartResult Failure(string error)
    {
        return new GameStartResult(false, error, null, []);
    }
}

public sealed record GameStepResult(bool Success, string? Error, string StateJson, IReadOnlyList<GameEvent> Events, PlayerAction? AppliedAction = null)
{
    public static GameStepResult Failure(string error, string stateJson)
    {
        return new GameStepResult(false, error, stateJson, []);
    }
}

public sealed record GameSeatSnapshot(int SeatNumber, Guid PersonaId, long StartingStack, long Stack, bool HasFolded, bool IsAllIn);

public sealed record GameSnapshot(
    bool IsComplete,
    int ButtonSeatNumber,
    int? SeatToActNumber,
    ActionOptions? ActionOptions,
    IReadOnlyList<GameSeatSnapshot> Seats);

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

/// <summary>Game-independent facts about a finished hand, used for results, statistics and XP.</summary>
public sealed record GameHandSummary(long PotTotal, int PlayersAtStart, int PlayersAtEnd, IReadOnlyList<GameHandSeatSummary> Seats);

/// <param name="StillInAtEnd">True when the player had not folded when the hand finished.</param>
public sealed record GameHandSeatSummary(int SeatNumber, Guid PersonaId, long StartingStack, long FinalStack, long AmountWon, bool StillInAtEnd)
{
    public long NetCredits => FinalStack - StartingStack;

    public bool IsWinner => AmountWon > 0;
}
