namespace AiPoker.Application.Tables.FindDueTableWork;

public sealed class DueTableWork(IReadOnlyList<Guid> tableIdsReadyToStartHand, IReadOnlyList<Guid> tableIdsWithExpiredTurn)
{
    public IReadOnlyList<Guid> TableIdsReadyToStartHand { get; } = tableIdsReadyToStartHand;

    public IReadOnlyList<Guid> TableIdsWithExpiredTurn { get; } = tableIdsWithExpiredTurn;
}
