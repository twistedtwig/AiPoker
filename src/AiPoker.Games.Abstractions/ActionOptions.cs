namespace AiPoker.Games.Abstractions;

public sealed record ActionOptions(int SeatNumber, IReadOnlyList<AvailableAction> Actions)
{
    public bool Allows(PlayerActionType type)
    {
        return Actions.Any(action => action.Type == type);
    }

    public AvailableAction? GetAction(PlayerActionType type)
    {
        return Actions.FirstOrDefault(action => action.Type == type);
    }
}
