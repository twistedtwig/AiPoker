using System.Linq.Expressions;
using AiPoker.Application.Common;
using AiPoker.Contracts.Realtime;
using AiPoker.Domain;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables.StandUp;

public sealed class StandUpCommandHandler : ICommandHandler<StandUpCommand>
{
    private readonly TableWorkflow _workflow;
    private readonly ITableLockProvider _lockProvider;

    public StandUpCommandHandler(TableWorkflow workflow, ITableLockProvider lockProvider)
    {
        _workflow = workflow;
        _lockProvider = lockProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(StandUpCommand command, CancellationToken cancellationToken)
    {
        using var tableLock = await _lockProvider.AcquireAsync(command.TableId, cancellationToken);

        var table = await _workflow.GetTableAsync(command.TableId, cancellationToken);
        var seat = table?.Seats.SingleOrDefault(existing => existing.PersonaId == command.Actor.PersonaId);
        if (table is null || seat is null)
        {
            return Results.Failure(FailureKind.NotFound, "You are not sitting at this table.");
        }

        await StandUpAsync(_workflow, table, seat, cancellationToken);
        await _workflow.SaveAndNotifyAsync(cancellationToken);
        return Results.Success();
    }

    /// <summary>
    /// Stands up every matching seat at every table, one table lock at a time. Used when an account is disabled or an
    /// AI persona is deactivated, so their chips go back to the account instead of being stranded on the table.
    /// </summary>
    internal static async Task StandUpEverywhereAsync(
        IAppDbContext dbContext,
        TableWorkflow workflow,
        ITableLockProvider lockProvider,
        Expression<Func<Seat, bool>> seatFilter,
        CancellationToken cancellationToken)
    {
        var tableIds = await dbContext.Seats
            .Where(seatFilter)
            .Select(seat => seat.TableId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var isMatch = seatFilter.Compile();
        foreach (var tableId in tableIds)
        {
            using var tableLock = await lockProvider.AcquireAsync(tableId, cancellationToken);
            var table = await workflow.GetTableAsync(tableId, cancellationToken);
            if (table is null)
            {
                continue;
            }

            foreach (var seat in table.Seats.Where(isMatch).ToList())
            {
                await StandUpAsync(workflow, table, seat, cancellationToken);
            }

            await workflow.SaveAndNotifyAsync(cancellationToken);
        }
    }

    internal static async Task StandUpAsync(TableWorkflow workflow, Table table, Seat seat, CancellationToken cancellationToken)
    {
        var hand = await workflow.GetCurrentHandAsync(table, cancellationToken);
        table.Touch();
        if (workflow.IsDealtIntoHand(table, hand, seat))
        {
            seat.LeaveAfterHand = true;
            seat.Status = SeatStatus.SittingOut;
            workflow.QueueSeatChanged(table, seat, TableEventTypes.SeatStatusChanged);
            return;
        }

        await workflow.CashOutAsync(table, seat, cancellationToken);
    }
}
