using AiPoker.Application.Common;
using AiPoker.Contracts;
using AiPoker.Domain;
using AiPoker.Games.Abstractions;
using AutoValidator.Impl;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Tables;

/// <summary>System command: deal the next hand at a table whose start time has arrived.</summary>
public sealed record StartNextHandCommand(ActorContext Actor, Guid TableId) : ICommand;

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

        var table = await _workflow.FindTableAsync(command.TableId, cancellationToken);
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

/// <summary>The persona to act folds, checks, calls, bets or raises.</summary>
public sealed record MakePlayerActionCommand(ActorContext Actor, Guid TableId, PlayerActionType ActionType, long Amount) : ICommand;

public sealed class MakePlayerActionCommandProfile : ClassValidationProfile
{
    public MakePlayerActionCommandProfile()
    {
        CreateMap<MakePlayerActionCommand>()
            .ForMember(command => command.TableId, (tableId, validator) => validator.IsNotEmpty(tableId, null))
            .ForMember(command => command.Amount, (amount, validator) => validator.MinValue(amount, 0L, null));
    }
}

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

        var table = await _workflow.FindTableAsync(command.TableId, cancellationToken);
        var seat = table?.Seats.SingleOrDefault(existing => existing.PersonaId == command.Actor.PersonaId);
        if (table is null || seat is null)
        {
            return Results.Failure(FailureKind.NotFound, "You are not sitting at this table.");
        }

        var hand = await _workflow.FindCurrentHandAsync(table, cancellationToken);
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

/// <summary>
/// System command: the player to act ran out of time. They check if they can, otherwise fold, and are sat out of
/// later hands so an absent player does not hold the table up.
/// </summary>
public sealed record ApplyTimeoutCommand(ActorContext Actor, Guid TableId) : ICommand;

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

        var table = await _workflow.FindTableAsync(command.TableId, cancellationToken);
        if (table is null)
        {
            return Results.Failure(FailureKind.NotFound, "Table not found.");
        }

        var hand = await _workflow.FindCurrentHandAsync(table, cancellationToken);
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
