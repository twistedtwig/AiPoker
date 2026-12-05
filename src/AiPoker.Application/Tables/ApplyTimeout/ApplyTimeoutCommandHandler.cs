using AiPoker.Application.Common;
using AiPoker.Contracts.Realtime;
using AiPoker.Domain;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Tables.ApplyTimeout;

public sealed class ApplyTimeoutCommandHandler : ICommandHandler<ApplyTimeoutCommand>
{
    private readonly TableWorkflow _workflow;
    private readonly ITableLockProvider _lockProvider;

    public ApplyTimeoutCommandHandler(TableWorkflow workflow, ITableLockProvider lockProvider)
    {
        _workflow = workflow;
        _lockProvider = lockProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(ApplyTimeoutCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Timeouts are applied by the server.");
        }

        using var tableLock = await _lockProvider.AcquireAsync(command.TableId, cancellationToken);

        var table = await _workflow.GetTableAsync(command.TableId, cancellationToken);
        if (table is null)
        {
            return Results.Failure(FailureKind.NotFound, "Table not found.");
        }

        var hand = await _workflow.GetCurrentHandAsync(table, cancellationToken);
        if (hand is null || hand.ActionDeadlineUtc is null || hand.ActionDeadlineUtc > _workflow.Now || hand.SeatToActNumber is null)
        {
            return Results.Failure(FailureKind.Conflict, "No turn has timed out.");
        }

        var seat = table.Seats.Single(existing => existing.SeatNumber == hand.SeatToActNumber);
        var step = _workflow.GetEngine(table).ApplyTimeout(hand.StateJson);
        if (!step.Success)
        {
            return Results.Failure(FailureKind.Conflict, step.Error ?? "The timeout could not be applied.");
        }

        var action = new HandAction
        {
            Id = Guid.NewGuid(),
            HandId = hand.Id,
            SeatNumber = seat.SeatNumber,
            PersonaId = seat.PersonaId ?? Guid.Empty,
            ActorType = ActorType.System,
            ActionType = step.AppliedAction?.Type.ToString() ?? "Timeout",
            WasTimeout = true,
            CreatedUtc = _workflow.Now,
        };

        if (seat.Status == SeatStatus.Playing)
        {
            seat.Status = SeatStatus.SittingOut;
            _workflow.QueueSeatChanged(table, seat, TableEventTypes.SeatStatusChanged);
        }

        await _workflow.ApplyStepAsync(table, hand, step, action, cancellationToken);
        await _workflow.SaveAndNotifyAsync(cancellationToken);
        return Results.Success();
    }
}
