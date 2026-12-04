namespace AiPoker.Games.Abstractions;

/// <param name="MinimumAmount">Smallest chips the action puts in (call amount, or bet/raise-to total).</param>
/// <param name="MaximumAmount">Largest chips the action puts in. Equal to minimum for fixed-limit games.</param>
public sealed record AvailableAction(PlayerActionType Type, long MinimumAmount, long MaximumAmount);
