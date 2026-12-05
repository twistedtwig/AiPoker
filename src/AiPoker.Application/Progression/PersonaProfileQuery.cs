using AiPoker.Application.Common;
using AiPoker.Contracts;
using AiPoker.Domain;
using AiPoker.Games.Abstractions;
using AiPoker.Games.Abstractions.Statistics;
using AiPoker.Games.TexasHoldem.Statistics;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Progression;

/// <summary>
/// A persona's profile. Everyone signed in sees the name, level, badges and headline results; XP, progress to the next
/// level and detailed Texas Hold'em statistics are only shown to the persona's own account.
/// </summary>
public sealed record GetPersonaProfileQuery(ActorContext Actor, Guid PersonaId) : IQuery;

public sealed class GetPersonaProfileQueryHandler : IQueryHandler<GetPersonaProfileQuery, PersonaProfileDto>
{
    private readonly IAppDbContext _dbContext;
    private readonly IBadgeCatalog _badgeCatalog;
    private readonly IGameEngineRegistry _registry;
    private readonly TimeProvider _timeProvider;

    public GetPersonaProfileQueryHandler(IAppDbContext dbContext, IBadgeCatalog badgeCatalog, IGameEngineRegistry registry, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _badgeCatalog = badgeCatalog;
        _registry = registry;
        _timeProvider = timeProvider;
    }

    public async Task<IQueryResult<PersonaProfileDto>> ExecuteAsync(GetPersonaProfileQuery query, CancellationToken cancellationToken)
    {
        var persona = await _dbContext.Personas.AsNoTracking().SingleOrDefaultAsync(existing => existing.Id == query.PersonaId, cancellationToken);
        if (persona is null)
        {
            return Results.QueryFailure<PersonaProfileDto>(FailureKind.NotFound, "Persona not found.");
        }

        var isMine = persona.AccountId == query.Actor.AccountId && !query.Actor.IsSystem;
        var badges = await _dbContext.PersonaBadges
            .AsNoTracking()
            .Where(badge => badge.PersonaId == persona.Id)
            .OrderByDescending(badge => badge.AwardedUtc)
            .ToListAsync(cancellationToken);
        var badgeDtos = badges
            .Select(badge => (Award: badge, Definition: _badgeCatalog.GetBadge(badge.BadgeId)))
            .Where(entry => entry.Definition is not null)
            .Select(entry => new BadgeAwardDto(entry.Award.BadgeId, entry.Definition!.Name, entry.Definition.Description, entry.Award.AwardedUtc))
            .ToList();

        var totals = await _dbContext.PersonaGameStatistics.AsNoTracking().Where(row => row.PersonaId == persona.Id).ToListAsync(cancellationToken);
        var games = totals
            .GroupBy(row => row.GameTypeId)
            .Select(group => ToGameSummary(group.Key, group.ToList()))
            .OrderByDescending(game => game.HandsPlayed)
            .ToList();

        PersonaXpDto? xp = null;
        IReadOnlyList<TexasHoldemStatisticsDto>? texasHoldem = null;
        if (isMine)
        {
            var progress = LevelCalculator.GetProgress(persona.CurrentXp);
            xp = new PersonaXpDto(persona.CurrentXp, persona.AllTimeXp, progress.XpIntoLevel, progress.XpForNextLevel, progress.PercentToNextLevel);
            texasHoldem = await FindTexasHoldemStatisticsAsync(persona.Id, cancellationToken);
        }

        return Results.Found(new PersonaProfileDto(
            persona.Id,
            persona.Name,
            persona.Type == PersonaType.Ai,
            persona.Level,
            persona.CreatedUtc,
            isMine,
            xp,
            badgeDtos,
            games,
            texasHoldem));
    }

    public static TexasHoldemStatisticsDto ToTexasHoldemDto(StatisticsPeriodType periodType, DateOnly periodStart, TexasHoldemCounters counters)
    {
        return new TexasHoldemStatisticsDto(
            periodType.ToString(),
            periodStart,
            counters.HandsDealt,
            Percent(counters.VoluntarilyEntered, counters.HandsDealt),
            Percent(counters.BetOrRaisedPreFlop, counters.ActedPreFlop),
            Percent(counters.BetOrRaisedFlop, counters.ActedFlop),
            Percent(counters.BetOrRaisedTurn, counters.ActedTurn),
            Percent(counters.BetOrRaisedRiver, counters.ActedRiver),
            Percent(counters.Checks, counters.ActionsTaken),
            Percent(counters.Folds, counters.ActionsTaken),
            Percent(counters.FoldedToRaisePreFlop, counters.FacedRaisePreFlop),
            Percent(counters.FoldedToRaiseFlop, counters.FacedRaiseFlop),
            Percent(counters.FoldedToRaiseTurn, counters.FacedRaiseTurn),
            Percent(counters.FoldedToRaiseRiver, counters.FacedRaiseRiver),
            Percent(counters.ChasedRiver, counters.SawTurn),
            Percent(counters.WonWithoutBestHand, counters.HandsWon),
            Ratio(counters.NetChips, counters.HandsDealt),
            Ratio(counters.HandsDealt, counters.HandsWon),
            Ratio(counters.SawFlop, counters.HandsWon));
    }

    private async Task<IReadOnlyList<TexasHoldemStatisticsDto>> FindTexasHoldemStatisticsAsync(Guid personaId, CancellationToken cancellationToken)
    {
        var today = StatisticsPeriods.ToDay(_timeProvider.GetUtcNow());
        var wanted = new[]
        {
            StatisticsPeriodType.AllTime,
            StatisticsPeriodType.Year,
            StatisticsPeriodType.Month,
            StatisticsPeriodType.Week,
            StatisticsPeriodType.Day,
        }.Select(periodType => (PeriodType: periodType, PeriodStart: StatisticsPeriods.GetPeriodStart(periodType, today))).ToList();
        var starts = wanted.Select(period => period.PeriodStart).Distinct().ToList();

        var rows = await _dbContext.TexasHoldemPeriodStatistics
            .AsNoTracking()
            .Where(row => row.PersonaId == personaId && starts.Contains(row.PeriodStart))
            .ToListAsync(cancellationToken);

        var result = new List<TexasHoldemStatisticsDto>();
        foreach (var (periodType, periodStart) in wanted)
        {
            var combined = new TexasHoldemCounterSet();
            foreach (var row in rows.Where(row => row.PeriodType == periodType && row.PeriodStart == periodStart))
            {
                combined.Add(row);
            }

            result.Add(ToTexasHoldemDto(periodType, periodStart, combined));
        }

        return result;
    }

    private GameStatisticsSummaryDto ToGameSummary(Guid gameTypeId, IReadOnlyList<Domain.Statistics.PersonaGameStatistics> rows)
    {
        var handsPlayed = rows.Sum(row => row.HandsPlayed);
        var handsWon = rows.Sum(row => row.HandsWon);
        return new GameStatisticsSummaryDto(
            gameTypeId,
            _registry.Contains(gameTypeId) ? _registry.GetEngine(gameTypeId).Definition.Name : "Unknown game",
            handsPlayed,
            handsWon,
            rows.Sum(row => row.HandsLost),
            Percent(handsWon, handsPlayed) ?? 0,
            Ratio(rows.Sum(row => row.SumPotSize), handsPlayed) ?? 0,
            Ratio(rows.Sum(row => row.SumAmountWon), handsWon) ?? 0,
            Ratio(rows.Sum(row => row.SumPlayersAtStart), handsPlayed) ?? 0,
            Ratio(rows.Sum(row => row.SumPlayersAtEnd), handsPlayed) ?? 0,
            rows.Sum(row => row.SumNetCredits),
            rows.Max(row => row.LargestPotWon));
    }

    private static decimal? Percent(long occurrences, long opportunities)
    {
        return opportunities == 0 ? null : Math.Round((decimal)occurrences * 100 / opportunities, 2);
    }

    private static decimal? Ratio(long numerator, long denominator)
    {
        return denominator == 0 ? null : Math.Round((decimal)numerator / denominator, 2);
    }
}
