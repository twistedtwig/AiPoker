using AiPoker.Games.Abstractions;
using AiPoker.Games.TexasHoldem.State;

namespace AiPoker.Games.TexasHoldem.Tests.Support;

public static class EngineTestExtensions
{
    public static TexasHoldemStepResult Act(this TexasHoldemEngine engine, TexasHoldemHandState state, int seatNumber, PlayerActionType type, long amount = 0)
    {
        var result = engine.ApplyAction(state, new PlayerAction(seatNumber, type, amount));
        result.Success.ShouldBeTrue(result.Error);
        return result;
    }

    public static long TotalChips(this TexasHoldemHandState state)
    {
        return state.Players.Sum(player => player.Stack) + state.Players.Sum(player => player.TotalContribution)
            - (state.IsComplete ? state.Players.Sum(player => player.TotalContribution) : 0);
    }
}
