using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using AiPoker.Application.Progression;
using AiPoker.Domain;
using AiPoker.Domain.Progression;
using AiPoker.Games.Abstractions.Statistics;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AiPoker.Application.Statistics;

/// <summary>
/// System command, run by a job for each finished hand: adds it to the all-time totals, records game-specific facts,
/// awards hand-win XP and asks for each player's period statistics to be rolled up shortly. Safe to run twice.
/// </summary>
public sealed record CalculateHandStatisticsCommand(ActorContext Actor, Guid HandId) : ICommand;

public sealed class CalculateHandStatisticsCommandHandler : ICommandHandler<CalculateHandStatisticsCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly HandOutcomeStatistics _outcomes;
    private readonly IEnumerable<IGameStatisticsModule> _modules;
    private readonly XpService _xpService;
    private readonly IBackgroundJobScheduler _scheduler;
    private readonly TimeProvider _timeProvider;
    private readonly BackgroundJobOptions _options;

    public CalculateHandStatisticsCommandHandler(
        IAppDbContext dbContext,
        HandOutcomeStatistics outcomes,
        IEnumerable<IGameStatisticsModule> modules,
        XpService xpService,
        IBackgroundJobScheduler scheduler,
        TimeProvider timeProvider,
        IOptions<BackgroundJobOptions> options)
    {
        _dbContext = dbContext;
        _outcomes = outcomes;
        _modules = modules;
        _xpService = xpService;
        _scheduler = scheduler;
        _timeProvider = timeProvider;
        _options = options.Value;
    }

    public async Task<ICommandResult> ExecuteAsync(CalculateHandStatisticsCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Statistics are calculated by the server.");
        }

        var hand = await _dbContext.Hands.SingleOrDefaultAsync(existing => existing.Id == command.HandId, cancellationToken);
        if (hand is null)
        {
            return Results.Failure(FailureKind.NotFound, "Hand not found.");
        }

        if (hand.StatisticsProcessedUtc is not null || hand.Status != HandStatus.Complete)
        {
            return Results.Success();
        }

        var now = _timeProvider.GetUtcNow();
        var results = await _dbContext.HandResults.Where(result => result.HandId == hand.Id).ToListAsync(cancellationToken);
        foreach (var result in results)
        {
            await _outcomes.AddToAllTimeTotalsAsync(result, cancellationToken);
        }

        foreach (var module in _modules.Where(module => results.Count > 0 && module.Handles(results[0].GameTypeId)))
        {
            await module.RecordHandAsync(hand, results, cancellationToken);
        }

        var personaIds = results.Select(result => result.PersonaId).ToList();
        var personas = await _dbContext.Personas.Where(persona => personaIds.Contains(persona.Id)).ToDictionaryAsync(persona => persona.Id, cancellationToken);
        foreach (var result in results.Where(result => result.IsWinner && result.EarnsXp && personas.ContainsKey(result.PersonaId)))
        {
            await _xpService.AwardAsync(personas[result.PersonaId], XpAwardReason.HandWon, hand.Id, XpRules.HandWonXp, result.OpponentAverageLevel, now, cancellationToken);
        }

        foreach (var personaId in personaIds.Distinct())
        {
            await _scheduler.ScheduleDebouncedAsync(
                BackgroundJobTypes.RollUpPersonaStatistics,
                personaId,
                TimeSpan.FromSeconds(_options.StatisticsBackoffSeconds),
                TimeSpan.FromSeconds(_options.StatisticsMaximumDelaySeconds),
                cancellationToken);
        }

        hand.StatisticsProcessedUtc = now;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Results.Success();
    }
}

/// <summary>System command: rolls a persona's new hands into their day, week, month, year and all-time statistics.</summary>
public sealed record RollUpPersonaStatisticsCommand(ActorContext Actor, Guid PersonaId) : ICommand;

public sealed class RollUpPersonaStatisticsCommandHandler : ICommandHandler<RollUpPersonaStatisticsCommand>
{
    private readonly HandOutcomeStatistics _outcomes;
    private readonly IEnumerable<IGameStatisticsModule> _modules;
    private readonly TimeProvider _timeProvider;

    public RollUpPersonaStatisticsCommandHandler(HandOutcomeStatistics outcomes, IEnumerable<IGameStatisticsModule> modules, TimeProvider timeProvider)
    {
        _outcomes = outcomes;
        _modules = modules;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(RollUpPersonaStatisticsCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Statistics are calculated by the server.");
        }

        var now = _timeProvider.GetUtcNow();
        await _outcomes.RollUpAsync(command.PersonaId, now, cancellationToken);
        foreach (var module in _modules)
        {
            await module.RollUpAsync(command.PersonaId, now, cancellationToken);
        }

        return Results.Success();
    }
}

/// <summary>
/// System command: recalculates everything derived for a persona — game facts, all-time totals, period rows and XP —
/// from the raw hands and awards using the current rules. Used after a statistic's definition or the XP rules change.
/// </summary>
public sealed record RebuildPersonaStatisticsCommand(ActorContext Actor, Guid PersonaId) : ICommand;

public sealed class RebuildPersonaStatisticsCommandHandler : ICommandHandler<RebuildPersonaStatisticsCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly HandOutcomeStatistics _outcomes;
    private readonly IEnumerable<IGameStatisticsModule> _modules;
    private readonly XpService _xpService;
    private readonly TimeProvider _timeProvider;

    public RebuildPersonaStatisticsCommandHandler(
        IAppDbContext dbContext,
        HandOutcomeStatistics outcomes,
        IEnumerable<IGameStatisticsModule> modules,
        XpService xpService,
        TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _outcomes = outcomes;
        _modules = modules;
        _xpService = xpService;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(RebuildPersonaStatisticsCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Statistics are rebuilt by the server.");
        }

        var persona = await _dbContext.Personas.SingleOrDefaultAsync(existing => existing.Id == command.PersonaId, cancellationToken);
        if (persona is null)
        {
            return Results.Failure(FailureKind.NotFound, "Persona not found.");
        }

        var now = _timeProvider.GetUtcNow();
        await _outcomes.ResetAsync(persona.Id, cancellationToken);
        foreach (var module in _modules)
        {
            await module.ResetAsync(persona.Id, cancellationToken);
        }

        await _outcomes.RollUpAsync(persona.Id, now, cancellationToken);
        foreach (var module in _modules)
        {
            await module.RollUpAsync(persona.Id, now, cancellationToken);
        }

        await _xpService.RebalanceAsync(persona, StatisticsPeriods.ToDay(now), cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Results.Success();
    }
}

/// <summary>System command: applies XP decay to every persona with XP, then updates their level.</summary>
public sealed record RecalculateCurrentXpCommand(ActorContext Actor) : ICommand;

public sealed class RecalculateCurrentXpCommandHandler : ICommandHandler<RecalculateCurrentXpCommand>
{
    private const int BatchSize = 500;

    private readonly IAppDbContext _dbContext;
    private readonly XpService _xpService;
    private readonly TimeProvider _timeProvider;

    public RecalculateCurrentXpCommandHandler(IAppDbContext dbContext, XpService xpService, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _xpService = xpService;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(RecalculateCurrentXpCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "XP is recalculated by the server.");
        }

        var today = StatisticsPeriods.ToDay(_timeProvider.GetUtcNow());
        var personaIds = await _dbContext.Personas
            .AsNoTracking()
            .Where(persona => persona.CurrentXp > 0 || persona.Level > 1)
            .Select(persona => persona.Id)
            .ToListAsync(cancellationToken);
        var updated = 0;
        foreach (var batch in personaIds.Chunk(BatchSize))
        {
            var personas = await _dbContext.Personas.Where(persona => batch.Contains(persona.Id)).ToListAsync(cancellationToken);
            foreach (var persona in personas)
            {
                await _xpService.RecalculateCurrentXpAsync(persona, today, cancellationToken);
                updated++;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new CommandResultWithValue<int>(updated);
    }
}

/// <summary>
/// System command, run by a job when a persona leaves a table: a session of more than the minimum number of hands that
/// ends with more chips than were bought in counts as winning a game and earns XP.
/// </summary>
public sealed record ProcessTableSessionCommand(ActorContext Actor, Guid SessionId) : ICommand;

public sealed class ProcessTableSessionCommandHandler : ICommandHandler<ProcessTableSessionCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly XpService _xpService;
    private readonly TimeProvider _timeProvider;

    public ProcessTableSessionCommandHandler(IAppDbContext dbContext, XpService xpService, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _xpService = xpService;
        _timeProvider = timeProvider;
    }

    public static bool IsGameWon(TableSession session)
    {
        return !session.IsOpen && session.HandsPlayed > XpRules.SessionMinimumHands && session.CashedOut > session.TotalBoughtIn;
    }

    public async Task<ICommandResult> ExecuteAsync(ProcessTableSessionCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Sessions are processed by the server.");
        }

        var session = await _dbContext.TableSessions.SingleOrDefaultAsync(existing => existing.Id == command.SessionId, cancellationToken);
        if (session is null)
        {
            return Results.Failure(FailureKind.NotFound, "Session not found.");
        }

        if (!IsGameWon(session))
        {
            return Results.Success();
        }

        var earnsXp = await _dbContext.Tables
            .Where(table => table.Id == session.TableId)
            .Join(_dbContext.Areas, table => table.AreaId, area => area.Id, (table, area) => area.EarnsXp)
            .SingleOrDefaultAsync(cancellationToken);
        var persona = await _dbContext.Personas.SingleOrDefaultAsync(existing => existing.Id == session.PersonaId, cancellationToken);
        if (!earnsXp || persona is null)
        {
            return Results.Success();
        }

        var opponentAverageLevel = session.SumOfOpponentAverageLevels / session.HandsPlayed;
        await _xpService.AwardAsync(persona, XpAwardReason.SessionWon, session.Id, XpRules.SessionWonXp, opponentAverageLevel, _timeProvider.GetUtcNow(), cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Results.Success();
    }
}
