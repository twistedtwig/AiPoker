using AiPoker.Application.Common;
using AiPoker.Games.Abstractions.Statistics;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Statistics;

/// <summary>
/// Builds week, month, year and all-time rows from smaller periods: weeks and months from days, years from months,
/// all-time from years. Rows only hold additive counters, so the totals are exact.
/// </summary>
public sealed class PeriodRollUp<TRow> where TRow : class, IPeriodStatisticsRow
{
    private static readonly (StatisticsPeriodType Target, StatisticsPeriodType Source)[] Levels =
    [
        (StatisticsPeriodType.Week, StatisticsPeriodType.Day),
        (StatisticsPeriodType.Month, StatisticsPeriodType.Day),
        (StatisticsPeriodType.Year, StatisticsPeriodType.Month),
        (StatisticsPeriodType.AllTime, StatisticsPeriodType.Year),
    ];

    private readonly IAppDbContext _dbContext;
    private readonly DbSet<TRow> _rows;
    private readonly Func<TRow> _create;
    private readonly Action<TRow, TRow> _add;
    private readonly Action<TRow> _reset;

    public PeriodRollUp(IAppDbContext dbContext, DbSet<TRow> rows, Func<TRow> create, Action<TRow, TRow> add, Action<TRow> reset)
    {
        _dbContext = dbContext;
        _rows = rows;
        _create = create;
        _add = add;
        _reset = reset;
    }

    /// <summary>Finds the row for a period, creating (but not saving) it when it does not exist yet.</summary>
    public async Task<TRow> GetOrCreateAsync(StatisticsKey key, StatisticsPeriodType periodType, DateOnly periodStart, CancellationToken cancellationToken)
    {
        var row = _rows.Local.FirstOrDefault(existing => Matches(existing, key, periodType, periodStart))
            ?? await _rows.FirstOrDefaultAsync(
                existing => existing.PersonaId == key.PersonaId
                    && existing.GameTypeId == key.GameTypeId
                    && existing.AreaId == key.AreaId
                    && existing.PeriodType == periodType
                    && existing.PeriodStart == periodStart,
                cancellationToken);
        if (row is not null)
        {
            return row;
        }

        row = _create();
        row.Id = Guid.NewGuid();
        row.PersonaId = key.PersonaId;
        row.GameTypeId = key.GameTypeId;
        row.AreaId = key.AreaId;
        row.PeriodType = periodType;
        row.PeriodStart = periodStart;
        _rows.Add(row);
        return row;
    }

    /// <summary>Recalculates every larger period containing one of <paramref name="days"/>. Saves after each level so the next level reads it.</summary>
    public async Task RebuildLargerPeriodsAsync(StatisticsKey key, IReadOnlyCollection<DateOnly> days, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
        foreach (var (target, source) in Levels)
        {
            var periodStarts = days.Select(day => StatisticsPeriods.GetPeriodStart(target, day)).Distinct();
            foreach (var periodStart in periodStarts)
            {
                var periodEnd = StatisticsPeriods.GetPeriodEnd(target, periodStart);
                var sources = await _rows
                    .Where(row => row.PersonaId == key.PersonaId
                        && row.GameTypeId == key.GameTypeId
                        && row.AreaId == key.AreaId
                        && row.PeriodType == source
                        && row.PeriodStart >= periodStart
                        && row.PeriodStart < periodEnd)
                    .ToListAsync(cancellationToken);
                var row = await GetOrCreateAsync(key, target, periodStart, cancellationToken);
                _reset(row);
                foreach (var sourceRow in sources)
                {
                    _add(row, sourceRow);
                }

                row.UpdatedUtc = now;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private static bool Matches(TRow row, StatisticsKey key, StatisticsPeriodType periodType, DateOnly periodStart)
    {
        return row.PersonaId == key.PersonaId
            && row.GameTypeId == key.GameTypeId
            && row.AreaId == key.AreaId
            && row.PeriodType == periodType
            && row.PeriodStart == periodStart;
    }
}

public sealed record StatisticsKey(Guid PersonaId, Guid GameTypeId, Guid AreaId);
