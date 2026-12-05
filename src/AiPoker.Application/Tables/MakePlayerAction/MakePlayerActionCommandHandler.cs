using AiPoker.Application.Common;
using AiPoker.Domain;
using AiPoker.Games.Abstractions;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Tables.MakePlayerAction;

public sealed class MakePlayerActionCommandHandler : ICommandHandler<MakePlayerActionCommand>
{
    private readonly TableWorkflow _workflow;
    private readonly ITableLockProvider _lockProvider;

    public MakePlayerActionCommandHandler(TableWorkflow workflow, ITableLockProvider lockProvider)
    {
        _workflow = workflow;
        _lockProvider = lockProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(MakePlayerActionCommand command, CancellationToken cancellationToken)
    {
        using var tableLock = await _lockProvider.AcquireAsync(command.TableId, cancellationToken);

        var table = await _workflow.GetTableAsync(command.TableId, cancellationToken);
        var seat = table?.Seats.SingleOrDefault(existing => existing.PersonaId == command.Actor.PersonaId);
        if (table is null || seat is null)
        {
            return Results.Failure(FailureKind.NotFound, "You are not sitting at this table.");
        }

        var hand = await _workflow.GetCurrentHandAsync(table, cancellationToken);
        if (hand is null)
        {
            return Results.Failure(FailureKind.Conflict, "No hand is being played.");
        }

        var step = _workflow.GetEngine(table).ApplyAction(hand.StateJson, new PlayerAction(seat.SeatNumber, command.ActionType, command.Amount));
        if (!step.Success)
        {
            return Results.Failure(FailureKind.Conflict, step.Error ?? "That action is not allowed.", "actionType");
        }

        var action = new HandAction
        {
            Id = Guid.NewGuid(),
            HandId = hand.Id,
            SeatNumber = seat.SeatNumber,
            PersonaId = command.Actor.PersonaId,
            ActorType = command.Actor.ActorType,
            ActionType = command.ActionType.ToString(),
            Amount = command.Amount,
            CreatedUtc = _workflow.Now,
        };
        await _workflow.ApplyStepAsync(table, hand, step, action, cancellationToken);
        await _workflow.SaveAndNotifyAsync(cancellationToken);
        return Results.Success();
    }
}
