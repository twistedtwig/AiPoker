using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using AiPoker.Contracts.Realtime;
using AiPoker.Domain;
using AiPoker.Games.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables;

/// <summary>
/// Shared steps used by several table commands: loading the table, applying engine results to the database, finishing
/// hands, cashing players out and telling the right people. Each command still owns its own decision logic.
/// </summary>
public sealed class TableWorkflow
{
    private readonly IAppDbContext _dbContext;
    private readonly IGameEngineRegistry _registry;
    private readonly ITableNotifier _notifier;
    private readonly TimeProvider _timeProvider;
    private readonly IBackgroundJobScheduler _scheduler;
    private readonly List<Func<CancellationToken, Task>> _pendingNotifications = [];

    public TableWorkflow(IAppDbContext dbContext, IGameEngineRegistry registry, ITableNotifier notifier, TimeProvider timeProvider, IBackgroundJobScheduler scheduler)
    {
        _dbContext = dbContext;
        _registry = registry;
        _notifier = notifier;
        _timeProvider = timeProvider;
        _scheduler = scheduler;
    }

    /// <summary>Starts a session when a persona takes a seat (not saved).</summary>
    public void OpenSession(Table table, Persona persona)
    {
        _dbContext.TableSessions.Add(new TableSession
        {
            Id = Guid.NewGuid(),
            TableId = table.Id,
            PersonaId = persona.Id,
            AccountId = persona.AccountId,
            SeatedUtc = Now,
        });
    }

    public async Task<TableSession?> GetOpenSessionAsync(Guid tableId, Guid personaId, CancellationToken cancellationToken)
    {
        return _dbContext.TableSessions.Local.FirstOrDefault(session => session.TableId == tableId && session.PersonaId == personaId && session.EndedUtc == null)
            ?? await _dbContext.TableSessions.FirstOrDefaultAsync(
                session => session.TableId == tableId && session.PersonaId == personaId && session.EndedUtc == null,
                cancellationToken);
    }

    /// <summary>
    /// Every open session at the table in one query. They stay tracked, so later <see cref="GetOpenSessionAsync"/>
    /// calls in the same command (e.g. cash-outs) find them without another round trip.
    /// </summary>
    public async Task<List<TableSession>> FindOpenSessionsAsync(Guid tableId, CancellationToken cancellationToken)
    {
        return await _dbContext.TableSessions
            .Where(session => session.TableId == tableId && session.EndedUtc == null)
            .ToListAsync(cancellationToken);
    }

    public DateTimeOffset Now => _timeProvider.GetUtcNow();

    public ICardGameEngine GetEngine(Table table)
    {
        return _registry.GetEngine(table.GameTypeId);
    }

    public async Task<Table?> GetTableAsync(Guid tableId, CancellationToken cancellationToken)
    {
        return await _dbContext.Tables
            .Include(table => table.Area)
            .Include(table => table.Seats)
            .ThenInclude(seat => seat.Persona)
            .SingleOrDefaultAsync(table => table.Id == tableId, cancellationToken);
    }

    public async Task<Persona?> GetActivePersonaAsync(ActorContext actor, CancellationToken cancellationToken)
    {
        return await _dbContext.Personas
            .Where(persona => persona.Id == actor.PersonaId && persona.AccountId == actor.AccountId && persona.IsActive)
            .Where(persona => _dbContext.Accounts.Any(account => account.Id == persona.AccountId && !account.IsDisabled))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Hand?> GetCurrentHandAsync(Table table, CancellationToken cancellationToken)
    {
        if (table.CurrentHandId is null)
        {
            return null;
        }

        return await _dbContext.Hands.SingleAsync(hand => hand.Id == table.CurrentHandId, cancellationToken);
    }

    public async Task EnsureObserverAsync(Table table, Persona persona, CancellationToken cancellationToken)
    {
        var exists = await _dbContext.TableObservers.AnyAsync(
            observer => observer.TableId == table.Id && observer.PersonaId == persona.Id,
            cancellationToken);
        if (!exists)
        {
            _dbContext.TableObservers.Add(new TableObserver
            {
                Id = Guid.NewGuid(),
                TableId = table.Id,
                PersonaId = persona.Id,
                AccountId = persona.AccountId,
                JoinedUtc = Now,
            });
        }
    }

    /// <summary>True when the seat was dealt into the current hand and has not folded.</summary>
    public bool IsInLiveHand(Table table, Hand? hand, Seat seat)
    {
        if (hand is null || hand.Status != HandStatus.InProgress)
        {
            return false;
        }

        var snapshot = GetEngine(table).GetSnapshot(hand.StateJson);
        return snapshot.Seats.Any(handSeat => handSeat.SeatNumber == seat.SeatNumber && !handSeat.HasFolded);
    }

    public bool IsDealtIntoHand(Table table, Hand? hand, Seat seat)
    {
        if (hand is null || hand.Status != HandStatus.InProgress)
        {
            return false;
        }

        return GetEngine(table).GetSnapshot(hand.StateJson).Seats.Any(handSeat => handSeat.SeatNumber == seat.SeatNumber);
    }

    public async Task CashOutAsync(Table table, Seat seat, CancellationToken cancellationToken)
    {
        if (seat.AccountId is not null && seat.Stack > 0)
        {
            var account = await _dbContext.Accounts.SingleAsync(existing => existing.Id == seat.AccountId, cancellationToken);
            _dbContext.CreditTransactions.Add(account.ReturnCreditsFromTable(Guid.NewGuid(), seat.Stack, table.Id, Now));
        }

        if (seat.PersonaId is not null)
        {
            var session = await GetOpenSessionAsync(table.Id, seat.PersonaId.Value, cancellationToken);
            if (session is not null)
            {
                session.CashedOut = seat.Stack;
                session.EndedUtc = Now;
                await _scheduler.EnqueueAsync(BackgroundJobTypes.ProcessTableSession, session.Id, cancellationToken);
            }
        }

        seat.Clear();
        QueueSeatChanged(table, seat, TableEventTypes.SeatVacated);
        QueueLobbyUpdate(table);
    }

    public void ScheduleNextHandIfReady(Table table)
    {
        if (table.CurrentHandId is not null || table.NextHandStartsUtc is not null || !table.IsOpen)
        {
            return;
        }

        var readyPlayers = table.Seats.Count(seat => seat.Status == SeatStatus.Playing && seat.Stack > 0);
        if (readyPlayers < table.MinimumPlayers)
        {
            return;
        }

        var delaySeconds = GetEngine(table).GetSettingsSummary(table.SettingsJson).DelayBetweenHandsSeconds;
        table.NextHandStartsUtc = Now.AddSeconds(delaySeconds);
        var startsUtc = table.NextHandStartsUtc.Value;
        QueueTableEvent(table.Id, TableEventTypes.NextHandScheduled, new NextHandScheduledPayload(startsUtc));
    }

    /// <summary>Saves an engine step: new state, seat stacks, the audit action, turn timer, and hand completion.</summary>
    public async Task ApplyStepAsync(
        Table table,
        Hand hand,
        GameStepResult step,
        HandAction? action,
        CancellationToken cancellationToken)
    {
        var engine = GetEngine(table);
        hand.StateJson = step.StateJson;
        var snapshot = engine.GetSnapshot(step.StateJson);
        UpdateHandAfterStep(table, hand, snapshot);

        if (action is not null)
        {
            hand.ActionCount++;
            action.SequenceNumber = hand.ActionCount;
            _dbContext.HandActions.Add(action);
        }

        QueueGameEvents(table, hand, step.Events, snapshot);
        if (snapshot.IsComplete)
        {
            await CompleteHandAsync(table, hand, snapshot, cancellationToken);
        }
        else
        {
            QueueTurnTimer(table, hand);
        }
    }

    public void UpdateHandAfterStep(Table table, Hand hand, GameSnapshot snapshot)
    {
        foreach (var handSeat in snapshot.Seats)
        {
            var seat = table.Seats.Single(existing => existing.SeatNumber == handSeat.SeatNumber);
            seat.Stack = handSeat.Stack;
        }

        hand.SeatToActNumber = snapshot.SeatToActNumber;
        hand.ActionDeadlineUtc = snapshot.SeatToActNumber is null
            ? null
            : Now.AddSeconds(GetEngine(table).GetSettingsSummary(table.SettingsJson).ActionTimeoutSeconds);
        table.Touch();
    }

    public void QueueGameEvents(Table table, Hand hand, IReadOnlyList<GameEvent> events, GameSnapshot snapshot)
    {
        var personaIdsBySeatNumber = snapshot.Seats.ToDictionary(seat => seat.SeatNumber, seat => seat.PersonaId);
        var tableId = table.Id;
        var handId = hand.Id;
        _pendingNotifications.Add(cancellationToken =>
            _notifier.PublishGameEventsAsync(tableId, handId, events, personaIdsBySeatNumber, cancellationToken));
    }

    public void QueueTurnTimer(Table table, Hand hand)
    {
        if (hand.SeatToActNumber is null || hand.ActionDeadlineUtc is null)
        {
            return;
        }

        QueueTableEvent(table.Id, TableEventTypes.TurnTimerStarted, new TurnTimerStartedPayload(hand.Id, hand.SeatToActNumber.Value, hand.ActionDeadlineUtc.Value));
    }

    public void QueueSeatChanged(Table table, Seat seat, string eventType)
    {
        QueueTableEvent(table.Id, eventType, TableMapping.ToSeatChangedPayload(seat));
    }

    public void QueueTableEvent(Guid tableId, string eventType, object payload)
    {
        _pendingNotifications.Add(cancellationToken => _notifier.PublishTableEventAsync(tableId, eventType, payload, cancellationToken));
    }

    public void QueueLobbyUpdate(Table table)
    {
        var lobbyEvent = new LobbyEventEnvelope(
            "TableUpdated",
            table.Id,
            table.Seats.Count(seat => !seat.IsFree),
            table.MaximumSeats,
            table.IsOpen);
        if (table.IsPublic)
        {
            _pendingNotifications.Add(cancellationToken => _notifier.PublishLobbyEventAsync(lobbyEvent, cancellationToken));
        }
    }

    /// <summary>Saves, then sends the queued notifications so nobody hears about a change that was not stored.</summary>
    public async Task SaveAndNotifyAsync(CancellationToken cancellationToken)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
        var notifications = _pendingNotifications.ToList();
        _pendingNotifications.Clear();
        foreach (var notification in notifications)
        {
            await notification(cancellationToken);
        }
    }

    private async Task CompleteHandAsync(Table table, Hand hand, GameSnapshot snapshot, CancellationToken cancellationToken)
    {
        hand.Status = HandStatus.Complete;
        hand.CompletedUtc = Now;
        hand.SeatToActNumber = null;
        hand.ActionDeadlineUtc = null;
        table.CurrentHandId = null;

        var summary = GetEngine(table).SummariseHand(hand.StateJson);
        var earnsXp = table.Area?.EarnsXp ?? await _dbContext.Areas
            .Where(area => area.Id == table.AreaId)
            .Select(area => area.EarnsXp)
            .SingleOrDefaultAsync(cancellationToken);
        var openSessions = await FindOpenSessionsAsync(table.Id, cancellationToken);
        var levelsBySeatNumber = summary.Seats.ToDictionary(
            handSeat => handSeat.SeatNumber,
            handSeat => table.Seats.Single(existing => existing.SeatNumber == handSeat.SeatNumber).Persona?.Level ?? 1);
        foreach (var handSeat in summary.Seats)
        {
            var seat = table.Seats.Single(existing => existing.SeatNumber == handSeat.SeatNumber);
            var opponentLevels = levelsBySeatNumber.Where(entry => entry.Key != handSeat.SeatNumber).Select(entry => entry.Value).ToList();
            var opponentAverageLevel = opponentLevels.Count == 0 ? 0 : opponentLevels.Average();
            _dbContext.HandResults.Add(new HandResult
            {
                Id = Guid.NewGuid(),
                HandId = hand.Id,
                TableId = table.Id,
                GameTypeId = table.GameTypeId,
                AreaId = table.AreaId,
                EarnsXp = earnsXp,
                PersonaId = handSeat.PersonaId,
                AccountId = seat.AccountId ?? Guid.Empty,
                SeatNumber = handSeat.SeatNumber,
                NetCredits = handSeat.NetCredits,
                AmountWon = handSeat.AmountWon,
                IsWinner = handSeat.IsWinner,
                PotTotal = summary.PotTotal,
                PlayersAtStart = summary.PlayersAtStart,
                PlayersAtEnd = summary.PlayersAtEnd,
                PersonaLevel = levelsBySeatNumber[handSeat.SeatNumber],
                OpponentAverageLevel = opponentAverageLevel,
                CreatedUtc = Now,
            });

            var session = openSessions.FirstOrDefault(open => open.PersonaId == handSeat.PersonaId);
            if (session is not null)
            {
                session.HandsPlayed++;
                session.SumOfOpponentAverageLevels += opponentAverageLevel;
            }
        }

        await _scheduler.EnqueueAsync(BackgroundJobTypes.CalculateHandStatistics, hand.Id, cancellationToken);

        foreach (var seat in table.Seats.Where(seat => !seat.IsFree))
        {
            if (seat.LeaveAfterHand)
            {
                await CashOutAsync(table, seat, cancellationToken);
                continue;
            }

            if (seat.Stack == 0 && seat.Status == SeatStatus.Playing)
            {
                seat.Status = SeatStatus.Seated;
            }

            QueueSeatChanged(table, seat, TableEventTypes.StackChanged);
        }

        ScheduleNextHandIfReady(table);
    }
}
