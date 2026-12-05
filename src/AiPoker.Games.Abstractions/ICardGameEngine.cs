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
