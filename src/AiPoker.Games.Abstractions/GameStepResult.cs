namespace AiPoker.Games.Abstractions;

public sealed record GameStepResult(bool Success, string? Error, string StateJson, IReadOnlyList<GameEvent> Events, PlayerAction? AppliedAction = null)
{
    public static GameStepResult Failure(string error, string stateJson)
    {
        return new GameStepResult(false, error, stateJson, []);
    }
}
