using AiPoker.Application.Common;
using AiPoker.Contracts;
using AiPoker.Domain;
using AiPoker.Games.Abstractions;
using AutoValidator.Impl;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables;

/// <summary>Creates the table the site starts with, if it does not exist yet.</summary>
public sealed record EnsureTableCommand(
    ActorContext Actor,
    Guid TableId,
    string Name,
    Guid GameTypeId,
    int MaximumSeats,
    bool IsPublic,
    bool IsOpen,
    string? SettingsJson,
    Guid? AreaId = null,
    int? MinimumLevel = null,
    int? MaximumLevel = null,
    long? MinimumAccountCredits = null,
    AllowedPersonaTypes AllowedPersonaTypes = AllowedPersonaTypes.Any) : ICommand;

public sealed class EnsureTableCommandProfile : ClassValidationProfile
{
    public EnsureTableCommandProfile()
    {
        CreateMap<EnsureTableCommand>()
            .ForMember(command => command.TableId, (tableId, validator) => validator.IsNotEmpty(tableId, null))
            .ForMember(command => command.GameTypeId, (gameTypeId, validator) => validator.IsNotEmpty(gameTypeId, null))
            .ForMember(command => command.Name, (name, validator) => validator.LengthBetween(name, 3, 50, null))
            .ForMember(command => command.MaximumSeats, (seats, validator) => validator.MinValue(seats, 2, null))
            .ForMember(command => command.MaximumSeats, (seats, validator) => validator.MaxValue(seats, 10, null));
    }
}

public sealed class EnsureTableCommandHandler : ICommandHandler<EnsureTableCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly IGameEngineRegistry _registry;
    private readonly TimeProvider _timeProvider;

    public EnsureTableCommandHandler(IAppDbContext dbContext, IGameEngineRegistry registry, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _registry = registry;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(EnsureTableCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Only the system can create tables at the moment.");
        }

        var existing = await _dbContext.Tables.SingleOrDefaultAsync(table => table.Name == command.Name, cancellationToken);
        if (existing is not null)
        {
            return new CommandResultWithGuidId(true, existing.Id);
        }

        if (!_registry.Contains(command.GameTypeId))
        {
            return Results.Failure(FailureKind.Invalid, "Unknown game type.", "gameTypeId");
        }

        var engine = _registry.GetEngine(command.GameTypeId);
        var settingsJson = command.SettingsJson ?? engine.CreateDefaultSettingsJson();
        var settingsErrors = engine.ValidateSettings(settingsJson);
        if (settingsErrors.Count > 0)
        {
            return Results.Failure(FailureKind.Invalid, string.Join(" ", settingsErrors), "settingsJson");
        }

        if (command.MaximumSeats > engine.Definition.MaximumPlayers)
        {
            return Results.Failure(FailureKind.Invalid, $"{engine.Definition.Name} allows at most {engine.Definition.MaximumPlayers} seats.", "maximumSeats");
        }

        var areaId = command.AreaId ?? Area.PublicAreaId;
        if (!await _dbContext.Areas.AnyAsync(area => area.Id == areaId, cancellationToken))
        {
            return Results.Failure(FailureKind.Invalid, "Unknown area.", "areaId");
        }

        if (command.MinimumLevel is not null && command.MaximumLevel is not null && command.MinimumLevel > command.MaximumLevel)
        {
            return Results.Failure(FailureKind.Invalid, "The minimum level cannot be above the maximum level.", "minimumLevel");
        }

        var table = new Table
        {
            Id = command.TableId,
            Name = command.Name,
            GameTypeId = command.GameTypeId,
            MinimumPlayers = engine.Definition.MinimumPlayers,
            MaximumSeats = command.MaximumSeats,
            IsPublic = command.IsPublic,
            IsOpen = command.IsOpen,
            AreaId = areaId,
            MinimumLevel = command.MinimumLevel,
            MaximumLevel = command.MaximumLevel,
            MinimumAccountCredits = command.MinimumAccountCredits,
            AllowedPersonaTypes = command.AllowedPersonaTypes,
            SettingsJson = settingsJson,
            CreatedUtc = _timeProvider.GetUtcNow(),
            Version = Guid.NewGuid(),
            Seats = Enumerable.Range(1, command.MaximumSeats)
                .Select(seatNumber => new Seat { Id = Guid.NewGuid(), TableId = command.TableId, SeatNumber = seatNumber })
                .ToList(),
        };
        _dbContext.Tables.Add(table);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new CommandResultWithGuidId(true, table.Id);
    }
}

/// <summary>Become an observer of a table, which allows seeing its seats and public events.</summary>
public sealed record JoinTableCommand(ActorContext Actor, Guid TableId) : ICommand;

public sealed class JoinTableCommandHandler : ICommandHandler<JoinTableCommand>
{
    private readonly TableWorkflow _workflow;

    public JoinTableCommandHandler(TableWorkflow workflow)
    {
        _workflow = workflow;
    }

    public async Task<ICommandResult> ExecuteAsync(JoinTableCommand command, CancellationToken cancellationToken)
    {
        var persona = await _workflow.FindActivePersonaAsync(command.Actor, cancellationToken);
        if (persona is null)
        {
            return Results.Failure(FailureKind.Forbidden, "Your persona is not active.");
        }

        var table = await _workflow.FindTableAsync(command.TableId, cancellationToken);
        if (table is null || !table.IsPublic)
        {
            return Results.Failure(FailureKind.NotFound, "Table not found.");
        }

        if (!table.IsOpen)
        {
            return Results.Failure(FailureKind.Conflict, "This table is closed.");
        }

        await _workflow.EnsureObserverAsync(table, persona, cancellationToken);
        await _workflow.SaveAndNotifyAsync(cancellationToken);
        return Results.Success();
    }
}

public sealed record TakeSeatCommand(ActorContext Actor, Guid TableId, int SeatNumber) : ICommand;

public sealed class TakeSeatCommandProfile : ClassValidationProfile
{
    public TakeSeatCommandProfile()
    {
        CreateMap<TakeSeatCommand>()
            .ForMember(command => command.TableId, (tableId, validator) => validator.IsNotEmpty(tableId, null))
            .ForMember(command => command.SeatNumber, (seatNumber, validator) => validator.MinValue(seatNumber, 1, null));
    }
}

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

        var persona = await _workflow.FindActivePersonaAsync(command.Actor, cancellationToken);
        if (persona is null)
        {
            return Results.Failure(FailureKind.Forbidden, "Your persona is not active.");
        }

        var table = await _workflow.FindTableAsync(command.TableId, cancellationToken);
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
        var reason = TableRequirements.FindReasonCannotSit(table, persona, accountCredits);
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

/// <summary>Move credits from the account onto the table in front of the persona's seat.</summary>
public sealed record BuyInCommand(ActorContext Actor, Guid TableId, long Amount) : ICommand;

public sealed class BuyInCommandProfile : ClassValidationProfile
{
    public BuyInCommandProfile()
    {
        CreateMap<BuyInCommand>()
            .ForMember(command => command.TableId, (tableId, validator) => validator.IsNotEmpty(tableId, null))
            .ForMember(command => command.Amount, (amount, validator) => validator.MinValue(amount, 1L, null));
    }
}

public sealed class BuyInCommandHandler : ICommandHandler<BuyInCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TableWorkflow _workflow;
    private readonly ITableLockProvider _lockProvider;

    public BuyInCommandHandler(IAppDbContext dbContext, TableWorkflow workflow, ITableLockProvider lockProvider)
    {
        _dbContext = dbContext;
        _workflow = workflow;
        _lockProvider = lockProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(BuyInCommand command, CancellationToken cancellationToken)
    {
        using var tableLock = await _lockProvider.AcquireAsync(command.TableId, cancellationToken);

        var table = await _workflow.FindTableAsync(command.TableId, cancellationToken);
        var seat = table?.Seats.SingleOrDefault(existing => existing.PersonaId == command.Actor.PersonaId);
        if (table is null || seat is null)
        {
            return Results.Failure(FailureKind.NotFound, "You are not sitting at this table.");
        }

        var hand = await _workflow.FindCurrentHandAsync(table, cancellationToken);
        if (_workflow.IsDealtIntoHand(table, hand, seat))
        {
            return Results.Failure(FailureKind.Conflict, "You can add chips once the current hand has finished.");
        }

        var summary = _workflow.GetEngine(table).GetSettingsSummary(table.SettingsJson);
        var newStack = seat.Stack + command.Amount;
        if (newStack < summary.MinimumBuyIn || newStack > summary.MaximumBuyIn)
        {
            return Results.Failure(
                FailureKind.Invalid,
                $"Your stack must end up between {summary.MinimumBuyIn} and {summary.MaximumBuyIn} credits (it is {seat.Stack}).",
                "amount");
        }

        var account = await _dbContext.Accounts.SingleAsync(existing => existing.Id == command.Actor.AccountId, cancellationToken);
        if (account.CurrentCredits < command.Amount)
        {
            return Results.Failure(FailureKind.Invalid, $"You only have {account.CurrentCredits} credits.", "amount");
        }

        _dbContext.CreditTransactions.Add(account.MoveCreditsToTable(Guid.NewGuid(), command.Amount, table.Id, _workflow.Now));
        var session = await _workflow.FindOpenSessionAsync(table.Id, command.Actor.PersonaId, cancellationToken);
        if (session is not null)
        {
            session.TotalBoughtIn += command.Amount;
        }

        seat.Stack = newStack;
        table.Touch();

        _workflow.QueueSeatChanged(table, seat, TableEventTypes.StackChanged);
        await _workflow.SaveAndNotifyAsync(cancellationToken);
        return Results.Success();
    }
}

/// <summary>Opt in to being dealt into hands from the next one.</summary>
public sealed record SitInCommand(ActorContext Actor, Guid TableId) : ICommand;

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

        var table = await _workflow.FindTableAsync(command.TableId, cancellationToken);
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

/// <summary>Skip the following hands but keep the seat. A hand already being played continues.</summary>
public sealed record SitOutCommand(ActorContext Actor, Guid TableId) : ICommand;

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

        var table = await _workflow.FindTableAsync(command.TableId, cancellationToken);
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

/// <summary>
/// Leave the seat and return the stack to the account. During a hand the player is sat out and leaves when it ends.
/// </summary>
public sealed record StandUpCommand(ActorContext Actor, Guid TableId) : ICommand;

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

        var table = await _workflow.FindTableAsync(command.TableId, cancellationToken);
        var seat = table?.Seats.SingleOrDefault(existing => existing.PersonaId == command.Actor.PersonaId);
        if (table is null || seat is null)
        {
            return Results.Failure(FailureKind.NotFound, "You are not sitting at this table.");
        }

        await StandUpAsync(_workflow, table, seat, cancellationToken);
        await _workflow.SaveAndNotifyAsync(cancellationToken);
        return Results.Success();
    }

    internal static async Task StandUpAsync(TableWorkflow workflow, Table table, Seat seat, CancellationToken cancellationToken)
    {
        var hand = await workflow.FindCurrentHandAsync(table, cancellationToken);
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

/// <summary>Stop observing a table; standing up first if seated.</summary>
public sealed record LeaveTableCommand(ActorContext Actor, Guid TableId) : ICommand;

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

        var table = await _workflow.FindTableAsync(command.TableId, cancellationToken);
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
