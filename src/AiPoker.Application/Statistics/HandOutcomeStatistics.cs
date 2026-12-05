using AiPoker.Application.Common;
using AiPoker.Domain;
using AiPoker.Domain.Statistics;
using AiPoker.Games.Abstractions.Statistics;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Statistics;

/// <summary>Game-independent statistics built from <see cref="HandResult"/> rows.</summary>
public sealed class HandOutcomeStatistics
{
    private readonly IAppDbContext _dbContext;
    private readonly PeriodRollUp<PersonaPeriodStatistics> _rollUp;

    public HandOutcomeStatistics(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
        _rollUp = new PeriodRollUp<PersonaPeriodStatistics>(
            dbContext,
            dbContext.PersonaPeriodStatistics,
            () => new PersonaPeriodStatistics(),
            (row, source) => row.Add(source),
            row => row.Reset());
    }

    /// <summary>Adds a hand to the near-real-time all-time totals (not saved).</summary>
    public async Task AddToAllTimeTotalsAsync(HandResult result, CancellationToken cancellationToken)
    {
        var totals = _dbContext.PersonaGameStatistics.Local.FirstOrDefault(existing => IsFor(existing, result))
            ?? await _dbContext.PersonaGameStatistics.FirstOrDefaultAsync(
                existing => existing.PersonaId == result.PersonaId && existing.GameTypeId == result.GameTypeId && existing.AreaId == result.AreaId,
                cancellationToken);
        if (totals is null)
        {
            totals = new PersonaGameStatistics
            {
                Id = Guid.NewGuid(),
                PersonaId = result.PersonaId,
                GameTypeId = result.GameTypeId,
                AreaId = result.AreaId,
            };
            _dbContext.PersonaGameStatistics.Add(totals);
        }

        totals.AddHand(result);
        if (result.CreatedUtc > totals.LastHandUtc)
        {
            totals.LastHandUtc = result.CreatedUtc;
        }
    }

    public async Task RollUpAsync(Guid personaId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var pending = await _dbContext.HandResults
            .Where(result => result.PersonaId == personaId && !result.IsRolledUp)
            .ToListAsync(cancellationToken);
        if (pending.Count == 0)
        {
            return;
        }

        var groups = pending
            .GroupBy(result => new StatisticsKey(result.PersonaId, result.GameTypeId, result.AreaId))
            .Select(group => (Key: group.Key, Days: group.Select(result => StatisticsPeriods.ToDay(result.CreatedUtc)).Distinct().ToList()))
            .ToList();

        foreach (var (key, days) in groups)
        {
            foreach (var day in days)
            {
                var dayStart = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
                var dayEnd = dayStart.AddDays(1);
                var results = await _dbContext.HandResults
                    .AsNoTracking()
                    .Where(result => result.PersonaId == key.PersonaId
                        && result.GameTypeId == key.GameTypeId
                        && result.AreaId == key.AreaId
                        && result.CreatedUtc >= dayStart
                        && result.CreatedUtc < dayEnd)
                    .ToListAsync(cancellationToken);
                var row = await _rollUp.GetOrCreateAsync(key, StatisticsPeriodType.Day, day, cancellationToken);
                row.Reset();
                foreach (var result in results)
                {
                    row.AddHand(result);
                }

                row.UpdatedUtc = now;
            }

            await _rollUp.RebuildLargerPeriodsAsync(key, days, now, cancellationToken);
        }

        foreach (var result in pending)
        {
            result.IsRolledUp = true;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Recalculates the all-time totals from raw results and clears the period rows, ready for a fresh roll-up. Only hands
    /// whose statistics job has already run are counted; the job still waiting for any other hand adds it as usual.
    /// </summary>
    public async Task ResetAsync(Guid personaId, CancellationToken cancellationToken)
    {
        await _dbContext.PersonaPeriodStatistics.Where(row => row.PersonaId == personaId).ExecuteDeleteAsync(cancellationToken);
        await _dbContext.PersonaGameStatistics.Where(row => row.PersonaId == personaId).ExecuteDeleteAsync(cancellationToken);
        await _dbContext.HandResults
            .Where(result => result.PersonaId == personaId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(result => result.IsRolledUp, false), cancellationToken);

        var results = await ProcessedResults(_dbContext, personaId).AsNoTracking().ToListAsync(cancellationToken);
        foreach (var result in results)
        {
            await AddToAllTimeTotalsAsync(result, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>A persona's hand results whose hand has already been through <c>CalculateHandStatistics</c>.</summary>
    public static IQueryable<HandResult> ProcessedResults(IAppDbContext dbContext, Guid personaId)
    {
        return dbContext.HandResults.Where(result => result.PersonaId == personaId
            && dbContext.Hands.Any(hand => hand.Id == result.HandId && hand.StatisticsProcessedUtc != null));
    }

    private static bool IsFor(PersonaGameStatistics totals, HandResult result)
    {
        return totals.PersonaId == result.PersonaId && totals.GameTypeId == result.GameTypeId && totals.AreaId == result.AreaId;
    }
}
