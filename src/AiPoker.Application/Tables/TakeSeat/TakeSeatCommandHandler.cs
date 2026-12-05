using AiPoker.Application.Common;
using AiPoker.Contracts.Realtime;
using AiPoker.Domain;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables.TakeSeat;

public sealed class TakeSeatCommandHandler : ICommandHandler<TakeSeatCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TableWorkflow _workflow;
    private readonly ITableLockProvider _lockProvider;

    public TakeSeatCommandHandler(IAppDbContext dbContext, TableWorkflow workflow, ITableLockProvider lockProvider)
    {
        _dbContext = dbContext;
        _workflow = workflow;
        _lockProvider = lockProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(TakeSeatCommand command, CancellationToken cancellationToken)
    {
        using var tableLock = await _lockProvider.AcquireAsync(command.TableId, cancellationToken);

        var persona = await _workflow.GetActivePersonaAsync(command.Actor, cancellationToken);
        if (persona is null)
        {
            return Results.Failure(FailureKind.Forbidden, "Your persona is not active.");
        }

        var table = await _workflow.GetTableAsync(command.TableId, cancellationToken);
        if (table is null || !table.IsPublic)
        {
            return Results.Failure(FailureKind.NotFound, "Table not found.");
        }

        if (!table.IsOpen)
        {
            return Results.Failure(FailureKind.Conflict, "This table is closed.");
        }

        if (table.Seats.Any(seat => seat.AccountId == persona.AccountId))
        {
            return Results.Failure(FailureKind.Conflict, "Your account already has a persona at this table. One account may only fill one seat per table.");
        }

        var seat = table.Seats.SingleOrDefault(existing => existing.SeatNumber == command.SeatNumber);
        if (seat is null)
        {
            return Results.Failure(FailureKind.Invalid, $"Seat numbers run from 1 to {table.MaximumSeats}.", "seatNumber");
        }

        if (!seat.IsFree)
        {
            return Results.Failure(FailureKind.Conflict, "That seat is taken.");
        }

        var accountCredits = await _dbContext.Accounts
            .Where(account => account.Id == persona.AccountId)
            .Select(account => account.CurrentCredits)
            .SingleAsync(cancellationToken);
        var reason = TableRequirements.GetReasonCannotSit(table, persona, accountCredits);
        if (reason is not null)
        {
            return Results.Failure(FailureKind.Forbidden, reason);
        }

        _workflow.OpenSession(table, persona);
        seat.PersonaId = persona.Id;
        seat.Persona = persona;
        seat.AccountId = persona.AccountId;
        seat.Stack = 0;
        seat.Status = SeatStatus.Seated;
        table.Touch();

        await _workflow.EnsureObserverAsync(table, persona, cancellationToken);
        _workflow.QueueSeatChanged(table, seat, TableEventTypes.SeatTaken);
        _workflow.QueueLobbyUpdate(table);
        await _workflow.SaveAndNotifyAsync(cancellationToken);
        return Results.Success();
    }
}
