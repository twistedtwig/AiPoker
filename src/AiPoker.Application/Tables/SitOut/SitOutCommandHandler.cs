using AiPoker.Application.Common;
using AiPoker.Contracts.Realtime;
using AiPoker.Domain;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Tables.SitOut;

public sealed class SitOutCommandHandler : ICommandHandler<SitOutCommand>
{
    private readonly TableWorkflow _workflow;
    private readonly ITableLockProvider _lockProvider;

    public SitOutCommandHandler(TableWorkflow workflow, ITableLockProvider lockProvider)
    {
        _workflow = workflow;
        _lockProvider = lockProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(SitOutCommand command, CancellationToken cancellationToken)
    {
        using var tableLock = await _lockProvider.AcquireAsync(command.TableId, cancellationToken);

        var table = await _workflow.GetTableAsync(command.TableId, cancellationToken);
        var seat = table?.Seats.SingleOrDefault(existing => existing.PersonaId == command.Actor.PersonaId);
        if (table is null || seat is null)
        {
            return Results.Failure(FailureKind.NotFound, "You are not sitting at this table.");
        }

        if (seat.Status != SeatStatus.Playing)
        {
            return Results.Success();
        }

        seat.Status = SeatStatus.SittingOut;
        if (table.CurrentHandId is null && table.Seats.Count(other => other.Status == SeatStatus.Playing && other.Stack > 0) < table.MinimumPlayers)
        {
            table.NextHandStartsUtc = null;
        }

        table.Touch();
        _workflow.QueueSeatChanged(table, seat, TableEventTypes.SeatStatusChanged);
        await _workflow.SaveAndNotifyAsync(cancellationToken);
        return Results.Success();
    }
}
