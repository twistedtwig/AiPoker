using AiPoker.Application.Common;
using AiPoker.Domain;
using AiPoker.Games.Abstractions.Statistics;
using AiPoker.Games.TexasHoldem;
using AiPoker.Games.TexasHoldem.Statistics;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Statistics;

/// <summary>Texas Hold'em (fixed limit and no limit) statistics: per-hand facts and their period roll-ups.</summary>
public sealed class TexasHoldemStatisticsModule : IGameStatisticsModule
{
    private readonly IAppDbContext _dbContext;
    private readonly PeriodRollUp<TexasHoldemPeriodStatistics> _rollUp;

    public TexasHoldemStatisticsModule(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
        _rollUp = new PeriodRollUp<TexasHoldemPeriodStatistics>(
            dbContext,
            dbContext.TexasHoldemPeriodStatistics,
            () => new TexasHoldemPeriodStatistics(),
            (row, source) => row.Add(source),
            row => row.Reset());
    }

    public bool Handles(Guid gameTypeId)
    {
        return gameTypeId == TexasHoldemGameTypes.FixedLimitId || gameTypeId == TexasHoldemGameTypes.NoLimitId;
    }

    public async Task RecordHandAsync(Hand hand, IReadOnlyList<HandResult> results, CancellationToken cancellationToken)
    {
        var existing = await _dbContext.TexasHoldemHandFacts
            .Where(fact => fact.HandId == hand.Id)
            .Select(fact => fact.PersonaId)
            .ToListAsync(cancellationToken);
        foreach (var fact in CreateFacts(hand, results).Where(fact => !existing.Contains(fact.PersonaId)))
        {
            _dbContext.TexasHoldemHandFacts.Add(fact);
        }
    }

    public async Task RollUpAsync(Guid personaId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var pending = await _dbContext.TexasHoldemHandFacts
            .Where(fact => fact.PersonaId == personaId && !fact.IsRolledUp)
            .ToListAsync(cancellationToken);
        if (pending.Count == 0)
        {
            return;
        }

        var groups = pending
            .GroupBy(fact => new StatisticsKey(fact.PersonaId, fact.GameTypeId, fact.AreaId))
            .Select(group => (Key: group.Key, Days: group.Select(fact => fact.Day).Distinct().ToList()))
            .ToList();

        foreach (var (key, days) in groups)
        {
            foreach (var day in days)
            {
                var facts = await _dbContext.TexasHoldemHandFacts
                    .AsNoTracking()
                    .Where(fact => fact.PersonaId == key.PersonaId && fact.GameTypeId == key.GameTypeId && fact.AreaId == key.AreaId && fact.Day == day)
                    .ToListAsync(cancellationToken);
                var row = await _rollUp.GetOrCreateAsync(key, StatisticsPeriodType.Day, day, cancellationToken);
                row.Reset();
                foreach (var fact in facts)
                {
                    row.Add(fact);
                }

                row.UpdatedUtc = now;
            }

            await _rollUp.RebuildLargerPeriodsAsync(key, days, now, cancellationToken);
        }

        foreach (var fact in pending)
        {
            fact.IsRolledUp = true;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ResetAsync(Guid personaId, CancellationToken cancellationToken)
    {
        await _dbContext.TexasHoldemPeriodStatistics.Where(row => row.PersonaId == personaId).ExecuteDeleteAsync(cancellationToken);
        await _dbContext.TexasHoldemHandFacts.Where(fact => fact.PersonaId == personaId).ExecuteDeleteAsync(cancellationToken);

        var results = await _dbContext.HandResults
            .AsNoTracking()
            .Where(result => result.PersonaId == personaId)
            .ToListAsync(cancellationToken);
        var handIds = results.Where(result => Handles(result.GameTypeId)).Select(result => result.HandId).Distinct().ToList();
        foreach (var batch in handIds.Chunk(200))
        {
            var hands = await _dbContext.Hands.AsNoTracking().Where(hand => batch.Contains(hand.Id)).ToListAsync(cancellationToken);
            foreach (var hand in hands)
            {
                var handResults = results.Where(result => result.HandId == hand.Id).ToList();
                foreach (var fact in CreateFacts(hand, handResults).Where(fact => fact.PersonaId == personaId))
                {
                    _dbContext.TexasHoldemHandFacts.Add(fact);
                }
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static IEnumerable<TexasHoldemHandFact> CreateFacts(Hand hand, IReadOnlyList<HandResult> results)
    {
        var state = TexasHoldemGameEngine.DeserializeState(hand.StateJson);
        var countersBySeat = TexasHoldemStatisticsCalculator.Calculate(state);
        foreach (var result in results)
        {
            if (!countersBySeat.TryGetValue(result.SeatNumber, out var counters))
            {
                continue;
            }

            var fact = new TexasHoldemHandFact
            {
                Id = Guid.NewGuid(),
                HandId = hand.Id,
                PersonaId = result.PersonaId,
                GameTypeId = result.GameTypeId,
                AreaId = result.AreaId,
                CompletedUtc = result.CreatedUtc,
                Day = StatisticsPeriods.ToDay(result.CreatedUtc),
            };
            fact.Add(counters);
            yield return fact;
        }
    }
}
