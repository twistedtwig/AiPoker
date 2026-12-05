using AiPoker.Application.Common;
using AiPoker.Contracts.Progression;
using AiPoker.Domain;
using AiPoker.Domain.Progression;
using AiPoker.Domain.Statistics;
using AiPoker.Games.Abstractions.Statistics;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Progression.FindRankings;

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
        if (query.Metric == RankingMetrics.Xp && periodStart is null && query.GameTypeId is null && query.AreaId is null)
        {
            ranked = await RankByCurrentXpAsync(query, aggregates, count, cancellationToken);
        }
        else if (query.Metric == RankingMetrics.Xp)
        {
            ranked = await RankByXpEarnedAsync(query, periodType, periodStart, aggregates, count, cancellationToken);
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

    /// <summary>All time across every game and area: the persona's current (decaying) XP, the figure their level comes from.</summary>
    private async Task<List<RankingAggregate>> RankByCurrentXpAsync(FindRankingsQuery query, IQueryable<RankingAggregate> aggregates, int count, CancellationToken cancellationToken)
    {
        var topPersonas = await FilterPersonas(query)
            .Where(persona => persona.CurrentXp > 0)
            .OrderByDescending(persona => persona.CurrentXp)
            .Select(persona => new { persona.Id, persona.CurrentXp })
            .Take(count)
            .ToListAsync(cancellationToken);
        return await AttachStatisticsAsync(topPersonas.Select(persona => (persona.Id, persona.CurrentXp)).ToList(), aggregates, cancellationToken);
    }

    /// <summary>
    /// A period, game type or area: the XP earned there, summed from the XP ledger without decay. Days come from the
    /// daily XP totals; a game type or area filter needs the awards themselves, joined to the table that earned them.
    /// </summary>
    private async Task<List<RankingAggregate>> RankByXpEarnedAsync(
        FindRankingsQuery query,
        StatisticsPeriodType periodType,
        DateOnly? periodStart,
        IQueryable<RankingAggregate> aggregates,
        int count,
        CancellationToken cancellationToken)
    {
        var personaIds = FilterPersonas(query).Select(persona => persona.Id);
        IQueryable<PersonaXpAmount> earned;
        if (query.GameTypeId is null && query.AreaId is null)
        {
            var dailies = _dbContext.PersonaXpDailies.AsNoTracking();
            if (periodStart is { } start)
            {
                var end = StatisticsPeriods.GetPeriodEnd(periodType, start);
                dailies = dailies.Where(daily => daily.Day >= start && daily.Day < end);
            }

            earned = dailies.Select(daily => new PersonaXpAmount { PersonaId = daily.PersonaId, Amount = daily.Amount });
        }
        else
        {
            var awards = _dbContext.XpAwards.AsNoTracking();
            if (periodStart is { } start)
            {
                var startUtc = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
                var endUtc = new DateTimeOffset(StatisticsPeriods.GetPeriodEnd(periodType, start).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
                awards = awards.Where(award => award.AwardedUtc >= startUtc && award.AwardedUtc < endUtc);
            }

            var fromHands =
                from award in awards.Where(award => award.Reason == XpAwardReason.HandWon)
                join hand in _dbContext.Hands on award.SourceId equals hand.Id
                join table in _dbContext.Tables on hand.TableId equals table.Id
                select new PersonaXpSource { PersonaId = award.PersonaId, Amount = award.Amount, GameTypeId = table.GameTypeId, AreaId = table.AreaId };
            var fromSessions =
                from award in awards.Where(award => award.Reason == XpAwardReason.SessionWon)
                join session in _dbContext.TableSessions on award.SourceId equals session.Id
                join table in _dbContext.Tables on session.TableId equals table.Id
                select new PersonaXpSource { PersonaId = award.PersonaId, Amount = award.Amount, GameTypeId = table.GameTypeId, AreaId = table.AreaId };
            var sources = fromHands.Concat(fromSessions);
            if (query.GameTypeId is not null)
            {
                sources = sources.Where(source => source.GameTypeId == query.GameTypeId);
            }

            if (query.AreaId is not null)
            {
                sources = sources.Where(source => source.AreaId == query.AreaId);
            }

            earned = sources.Select(source => new PersonaXpAmount { PersonaId = source.PersonaId, Amount = source.Amount });
        }

        // Summed in memory: SQLite (used by the tests) cannot sum decimals, and the rows are already narrowed to one period.
        var rows = await earned.Where(row => personaIds.Contains(row.PersonaId)).ToListAsync(cancellationToken);
        var top = rows
            .GroupBy(row => row.PersonaId)
            .Select(group => (PersonaId: group.Key, Xp: group.Sum(row => row.Amount)))
            .Where(total => total.Xp > 0)
            .OrderByDescending(total => total.Xp)
            .Take(count)
            .ToList();
        return await AttachStatisticsAsync(top, aggregates, cancellationToken);
    }

    private IQueryable<Persona> FilterPersonas(FindRankingsQuery query)
    {
        var personas = _dbContext.Personas.AsNoTracking().Where(persona => persona.IsActive);
        if (query.MinimumLevel is not null)
        {
            personas = personas.Where(persona => persona.Level >= query.MinimumLevel);
        }

        if (query.MaximumLevel is not null)
        {
            personas = personas.Where(persona => persona.Level <= query.MaximumLevel);
        }

        return personas;
    }

    private static async Task<List<RankingAggregate>> AttachStatisticsAsync(
        IReadOnlyList<(Guid PersonaId, decimal Xp)> ranked,
        IQueryable<RankingAggregate> aggregates,
        CancellationToken cancellationToken)
    {
        var personaIds = ranked.Select(entry => entry.PersonaId).ToList();
        var statistics = await aggregates
            .Where(aggregate => personaIds.Contains(aggregate.PersonaId))
            .ToDictionaryAsync(aggregate => aggregate.PersonaId, cancellationToken);
        return ranked
            .Select(entry =>
            {
                var aggregate = statistics.GetValueOrDefault(entry.PersonaId) ?? new RankingAggregate { PersonaId = entry.PersonaId };
                aggregate.Xp = entry.Xp;
                return aggregate;
            })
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
            RankingMetrics.Xp => Math.Floor(aggregate.Xp),
            RankingMetrics.PercentHandsWon => aggregate.HandsPlayed == 0 ? 0 : Math.Round((decimal)aggregate.HandsWon * 100 / aggregate.HandsPlayed, 2),
            RankingMetrics.LargestPot => aggregate.LargestPotWon,
            _ => aggregate.NetCredits,
        };
    }

    private sealed class RankingAggregate
    {
        public Guid PersonaId { get; set; }

        public int HandsPlayed { get; set; }

        public int HandsWon { get; set; }

        public long NetCredits { get; set; }

        public long LargestPotWon { get; set; }

        public decimal Xp { get; set; }
    }

    private sealed class PersonaXpAmount
    {
        public Guid PersonaId { get; set; }

        public decimal Amount { get; set; }
    }

    private sealed class PersonaXpSource
    {
        public Guid PersonaId { get; set; }

        public decimal Amount { get; set; }

        public Guid GameTypeId { get; set; }

        public Guid AreaId { get; set; }
    }
}
