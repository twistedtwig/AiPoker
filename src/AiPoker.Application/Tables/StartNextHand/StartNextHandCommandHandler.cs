using AiPoker.Application.Common;
using AiPoker.Domain;
using AiPoker.Games.Abstractions;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Tables.StartNextHand;

public sealed class StartNextHandCommandHandler : ICommandHandler<StartNextHandCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TableWorkflow _workflow;
    private readonly ITableLockProvider _lockProvider;

    public StartNextHandCommandHandler(IAppDbContext dbContext, TableWorkflow workflow, ITableLockProvider lockProvider)
    {
        _dbContext = dbContext;
        _workflow = workflow;
        _lockProvider = lockProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(StartNextHandCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Hands are started by the server.");
        }

        using var tableLock = await _lockProvider.AcquireAsync(command.TableId, cancellationToken);

        var table = await _workflow.GetTableAsync(command.TableId, cancellationToken);
        if (table is null)
        {
            return Results.Failure(FailureKind.NotFound, "Table not found.");
        }

        if (table.CurrentHandId is not null || table.NextHandStartsUtc is null || table.NextHandStartsUtc > _workflow.Now)
        {
            return Results.Failure(FailureKind.Conflict, "No hand is due to start at this table.");
        }

        table.NextHandStartsUtc = null;
        table.Touch();

        var dealtSeats = table.Seats
            .Where(seat => seat.Status == SeatStatus.Playing && seat.Stack > 0 && seat.PersonaId is not null)
            .OrderBy(seat => seat.SeatNumber)
            .ToList();
        if (dealtSeats.Count < table.MinimumPlayers)
        {
            await _workflow.SaveAndNotifyAsync(cancellationToken);
            return Results.Failure(FailureKind.Conflict, "Not enough players are ready.");
        }

        var engine = _workflow.GetEngine(table);
        var hand = new Hand
        {
            Id = Guid.NewGuid(),
            TableId = table.Id,
            HandNumber = table.HandsPlayed + 1,
            Status = HandStatus.InProgress,
            StartedUtc = _workflow.Now,
        };

        var start = engine.StartHand(new GameStartRequest(
            hand.Id,
            hand.HandNumber,
            table.SettingsJson,
            dealtSeats.Select(seat => new GameSeat(seat.SeatNumber, seat.PersonaId!.Value, seat.Stack, seat.MustPostEntryBlind)).ToList(),
            table.LastButtonSeatNumber));
        if (!start.Success || start.StateJson is null)
        {
            await _workflow.SaveAndNotifyAsync(cancellationToken);
            return Results.Failure(FailureKind.Conflict, start.Error ?? "The hand could not be started.");
        }

        hand.StateJson = start.StateJson;
        _dbContext.Hands.Add(hand);
        table.CurrentHandId = hand.Id;
        table.HandsPlayed = hand.HandNumber;

        var snapshot = engine.GetSnapshot(start.StateJson);
        table.LastButtonSeatNumber = snapshot.ButtonSeatNumber;
        foreach (var seat in dealtSeats)
        {
            seat.MustPostEntryBlind = false;
        }

        await _workflow.ApplyStepAsync(table, hand, new GameStepResult(true, null, start.StateJson, start.Events), null, cancellationToken);
        await _workflow.SaveAndNotifyAsync(cancellationToken);
        return new CommandResultWithGuidId(true, hand.Id);
    }
}
