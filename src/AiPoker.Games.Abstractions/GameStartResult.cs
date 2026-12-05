namespace AiPoker.Games.Abstractions;

public sealed record GameStartResult(bool Success, string? Error, string? StateJson, IReadOnlyList<GameEvent> Events)
{
    public static GameStartResult Failure(string error)
    {
        return new GameStartResult(false, error, null, []);
    }
}
