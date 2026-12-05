using AiPoker.Application.Common;
using AiPoker.Contracts.Realtime;
using AiPoker.Domain;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Tables.SitIn;

public sealed class SitInCommandHandler : ICommandHandler<SitInCommand>
{
    private readonly TableWorkflow _workflow;
    private readonly ITableLockProvider _lockProvider;

    public SitInCommandHandler(TableWorkflow workflow, ITableLockProvider lockProvider)
    {
        _workflow = workflow;
        _lockProvider = lockProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(SitInCommand command, CancellationToken cancellationToken)
    {
        using var tableLock = await _lockProvider.AcquireAsync(command.TableId, cancellationToken);

        var table = await _workflow.GetTableAsync(command.TableId, cancellationToken);
        var seat = table?.Seats.SingleOrDefault(existing => existing.PersonaId == command.Actor.PersonaId);
        if (table is null || seat is null)
        {
            return Results.Failure(FailureKind.NotFound, "You are not sitting at this table.");
        }

        if (seat.Stack <= 0)
        {
            return Results.Failure(FailureKind.Conflict, "Buy in before joining the next hand.");
        }

        if (seat.Status == SeatStatus.Playing)
        {
            return Results.Success();
        }

        var gameIsRunning = table.Seats.Count(other => other.Id != seat.Id && other.Status == SeatStatus.Playing && other.Stack > 0) >= 2;
        seat.MustPostEntryBlind = gameIsRunning;
        seat.Status = SeatStatus.Playing;
        seat.LeaveAfterHand = false;
        table.Touch();

        _workflow.QueueSeatChanged(table, seat, TableEventTypes.SeatStatusChanged);
        _workflow.ScheduleNextHandIfReady(table);
        await _workflow.SaveAndNotifyAsync(cancellationToken);
        return Results.Success();
    }
}
