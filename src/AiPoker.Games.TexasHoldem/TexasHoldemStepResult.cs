using AiPoker.Games.Abstractions;

namespace AiPoker.Games.TexasHoldem;

public sealed record TexasHoldemStepResult(bool Success, string? Error, IReadOnlyList<GameEvent> Events, PlayerAction? AppliedAction = null)
{
    public static TexasHoldemStepResult Failure(string error)
    {
        return new TexasHoldemStepResult(false, error, []);
    }
}
