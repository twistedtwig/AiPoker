using AiPoker.Application.Common;
using AiPoker.Application.Tables.StandUp;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables.LeaveTable;

public sealed class LeaveTableCommandHandler : ICommandHandler<LeaveTableCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TableWorkflow _workflow;
    private readonly ITableLockProvider _lockProvider;

    public LeaveTableCommandHandler(IAppDbContext dbContext, TableWorkflow workflow, ITableLockProvider lockProvider)
    {
        _dbContext = dbContext;
        _workflow = workflow;
        _lockProvider = lockProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(LeaveTableCommand command, CancellationToken cancellationToken)
    {
        using var tableLock = await _lockProvider.AcquireAsync(command.TableId, cancellationToken);

        var table = await _workflow.GetTableAsync(command.TableId, cancellationToken);
        if (table is null)
        {
            return Results.Failure(FailureKind.NotFound, "Table not found.");
        }

        var seat = table.Seats.SingleOrDefault(existing => existing.PersonaId == command.Actor.PersonaId);
        if (seat is not null)
        {
            await StandUpCommandHandler.StandUpAsync(_workflow, table, seat, cancellationToken);
        }

        if (seat is null || !seat.LeaveAfterHand)
        {
            var observers = await _dbContext.TableObservers
                .Where(observer => observer.TableId == table.Id && observer.PersonaId == command.Actor.PersonaId)
                .ToListAsync(cancellationToken);
            foreach (var observer in observers)
            {
                _dbContext.TableObservers.Remove(observer);
            }
        }

        await _workflow.SaveAndNotifyAsync(cancellationToken);
        return Results.Success();
    }
}
