using AiPoker.Games.Abstractions;

namespace AiPoker.Web.Tables;

public static class ActionLabels
{
    public static string Describe(PlayerActionType actionType, long amount)
    {
        return actionType switch
        {
            PlayerActionType.Fold => "Fold",
            PlayerActionType.Check => "Check",
            PlayerActionType.Call => $"Call {amount}",
            PlayerActionType.Bet => $"Bet {amount}",
            PlayerActionType.Raise => $"Raise to {amount}",
            _ => actionType.ToString(),
        };
    }

    /// <summary>True when the player may choose the amount (no-limit bets and raises).</summary>
    public static bool HasAmountChoice(AvailableAction action)
    {
        return action.Type is PlayerActionType.Bet or PlayerActionType.Raise && action.MaximumAmount > action.MinimumAmount;
    }

    public static long ClampAmount(AvailableAction action, long amount)
    {
        return Math.Clamp(amount, action.MinimumAmount, Math.Max(action.MinimumAmount, action.MaximumAmount));
    }
}
