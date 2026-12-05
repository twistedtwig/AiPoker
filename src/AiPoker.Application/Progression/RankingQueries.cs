using AiPoker.Application.Common;
using AiPoker.Contracts;
using AiPoker.Domain;
using AiPoker.Domain.Statistics;
using AiPoker.Games.Abstractions.Statistics;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Progression;

/// <summary>
/// Leaderboards, read from the statistics tables rather than raw hands. Only hands in areas that earn XP count.
/// All-time rankings use the near-real-time totals; other periods use the rolled-up period rows.
/// </summary>
/// <param name="PeriodStart">Any day inside the period wanted; defaults to today.</param>
/// <param name="MinimumHands">Hands needed to appear; defaults to 100 for % hands won and 1 otherwise.</param>
public sealed record FindRankingsQuery(
    string Metric = RankingMetrics.MostWon,
    string Period = RankingPeriods.AllTime,
    Guid? GameTypeId = null,
    Guid? AreaId = null,
    int? MinimumLevel = null,
    int? MaximumLevel = null,
    int? MinimumHands = null,
    DateOnly? PeriodStart = null,
    int Count = 100) : IQuery;

public sealed class FindRankingsQueryHandler : IQueryHandler<FindRankingsQuery, RankingListDto>
{
    public const int DefaultMinimumHandsForPercentage = 100;

    private readonly IAppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public FindRankingsQueryHandler(IAppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<IQueryResult<RankingListDto>> ExecuteAsync(FindRankingsQuery query, CancellationToken cancellationToken)
    {
        if (!RankingMetrics.All.Contains(query.Metric))
        {
            return Results.QueryFailure<RankingListDto>(FailureKind.Invalid, $"Unknown metric. Use one of: {string.Join(", ", RankingMetrics.All)}.");
        }

        if (!RankingPeriods.All.Contains(query.Period))
        {
            return Results.QueryFailure<RankingListDto>(FailureKind.Invalid, $"Unknown period. Use one of: {string.Join(", ", RankingPeriods.All)}.");
        }

        var count = Math.Clamp(query.Count, 1, 500);
        var minimumHands = Math.Max(1, query.MinimumHands ?? (query.Metric == RankingMetrics.PercentHandsWon ? DefaultMinimumHandsForPercentage : 1));
        var periodType = Enum.Parse<StatisticsPeriodType>(query.Period);
        DateOnly? periodStart = periodType == StatisticsPeriodType.AllTime
            ? null
            : StatisticsPeriods.GetPeriodStart(periodType, query.PeriodStart ?? StatisticsPeriods.ToDay(_timeProvider.GetUtcNow()));

        var aggregates = periodStart is null
            ? Aggregate(Filter(_dbContext.PersonaGameStatistics.AsNoTracking(), query))
            : Aggregate(Filter(
                _dbContext.PersonaPeriodStatistics.AsNoTracking().Where(row => row.PeriodType == periodType && row.PeriodStart == periodStart),
                query));

        List<RankingAggregate> ranked;
        if (query.Metric == RankingMetrics.Xp)
        {
            ranked = await RankByXpAsync(query, aggregates, count, cancellationToken);
        }
        else
        {
            var qualifying = aggregates.Where(aggregate => aggregate.HandsPlayed >= minimumHands);
            var ordered = query.Metric switch
            {
                RankingMetrics.PercentHandsWon => qualifying.OrderByDescending(aggregate => (double)aggregate.HandsWon / aggregate.HandsPlayed),
                RankingMetrics.LargestPot => qualifying.OrderByDescending(aggregate => aggregate.LargestPotWon),
                _ => qualifying.OrderByDescending(aggregate => aggregate.NetCredits),
            };
            ranked = await ordered.ThenByDescending(aggregate => aggregate.HandsPlayed).Take(count).ToListAsync(cancellationToken);
        }

        var personaIds = ranked.Select(aggregate => aggregate.PersonaId).ToList();
        var personas = await _dbContext.Personas
            .AsNoTracking()
            .Where(persona => personaIds.Contains(persona.Id))
            .ToDictionaryAsync(persona => persona.Id, cancellationToken);

        var items = ranked
            .Where(aggregate => personas.ContainsKey(aggregate.PersonaId))
            .Select((aggregate, index) =>
            {
                var persona = personas[aggregate.PersonaId];
                return new RankingDto(
                    index + 1,
                    persona.Id,
                    persona.Name,
                    persona.Type == PersonaType.Ai,
                    persona.Level,
                    GetValue(query.Metric, aggregate, persona),
                    aggregate.HandsPlayed,
                    aggregate.HandsWon,
                    aggregate.NetCredits,
                    aggregate.LargestPotWon);
            })
            .ToList();

        return Results.Found(new RankingListDto(query.Metric, query.Period, periodStart, query.GameTypeId, query.AreaId, minimumHands, items));
    }

    private async Task<List<RankingAggregate>> RankByXpAsync(FindRankingsQuery query, IQueryable<RankingAggregate> aggregates, int count, CancellationToken cancellationToken)
    {
        var personas = _dbContext.Personas.AsNoTracking().Where(persona => persona.IsActive && persona.CurrentXp > 0);
        if (query.MinimumLevel is not null)
        {
            personas = personas.Where(persona => persona.Level >= query.MinimumLevel);
        }

        if (query.MaximumLevel is not null)
        {
            personas = personas.Where(persona => persona.Level <= query.MaximumLevel);
        }

        var topPersonaIds = await personas
            .OrderByDescending(persona => persona.CurrentXp)
            .Select(persona => persona.Id)
            .Take(count)
            .ToListAsync(cancellationToken);
        var statistics = await aggregates
            .Where(aggregate => topPersonaIds.Contains(aggregate.PersonaId))
            .ToDictionaryAsync(aggregate => aggregate.PersonaId, cancellationToken);
        return topPersonaIds
            .Select(personaId => statistics.GetValueOrDefault(personaId) ?? new RankingAggregate { PersonaId = personaId })
            .ToList();
    }

    private IQueryable<TRow> Filter<TRow>(IQueryable<TRow> rows, FindRankingsQuery query) where TRow : class, IPersonaStatisticsRow
    {
        var xpAreaIds = _dbContext.Areas.Where(area => area.EarnsXp).Select(area => area.Id);
        rows = rows.Where(row => xpAreaIds.Contains(row.AreaId));
        if (query.GameTypeId is not null)
        {
            rows = rows.Where(row => row.GameTypeId == query.GameTypeId);
        }

        if (query.AreaId is not null)
        {
            rows = rows.Where(row => row.AreaId == query.AreaId);
        }

        if (query.MinimumLevel is not null)
        {
            rows = rows.Where(row => _dbContext.Personas.Any(persona => persona.Id == row.PersonaId && persona.Level >= query.MinimumLevel));
        }

        if (query.MaximumLevel is not null)
        {
            rows = rows.Where(row => _dbContext.Personas.Any(persona => persona.Id == row.PersonaId && persona.Level <= query.MaximumLevel));
        }

        return rows;
    }

    private static IQueryable<RankingAggregate> Aggregate<TRow>(IQueryable<TRow> rows) where TRow : HandOutcomeCounters, IPersonaStatisticsRow
    {
        return rows
            .GroupBy(row => row.PersonaId)
            .Select(group => new RankingAggregate
            {
                PersonaId = group.Key,
                HandsPlayed = group.Sum(row => row.HandsPlayed),
                HandsWon = group.Sum(row => row.HandsWon),
                NetCredits = group.Sum(row => row.SumNetCredits),
                LargestPotWon = group.Max(row => row.LargestPotWon),
            });
    }

    private static decimal GetValue(string metric, RankingAggregate aggregate, Persona persona)
    {
        return metric switch
        {
            RankingMetrics.Xp => Math.Floor(persona.CurrentXp),
            RankingMetrics.PercentHandsWon => aggregate.HandsPlayed == 0 ? 0 : Math.Round((decimal)aggregate.HandsWon * 100 / aggregate.HandsPlayed, 2),
            RankingMetrics.LargestPot => aggregate.LargestPotWon,
            _ => aggregate.NetCredits,
        };
    }
}

public sealed class RankingAggregate
{
    public Guid PersonaId { get; set; }

    public int HandsPlayed { get; set; }

    public int HandsWon { get; set; }

    public long NetCredits { get; set; }

    public long LargestPotWon { get; set; }
}
