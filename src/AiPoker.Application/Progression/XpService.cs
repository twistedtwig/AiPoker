using AiPoker.Application.Common;
using AiPoker.Domain;
using AiPoker.Domain.Progression;
using AiPoker.Games.Abstractions.Statistics;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Progression;

/// <summary>Adds XP awards and keeps a persona's daily totals, current XP, all-time XP and level in step. Nothing is saved here.</summary>
public sealed class XpService
{
    private readonly IAppDbContext _dbContext;

    public XpService(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>Awards XP once per persona, reason and source; returns null when it was already awarded.</summary>
    public async Task<XpAward?> AwardAsync(
        Persona persona,
        XpAwardReason reason,
        Guid sourceId,
        int baseAmount,
        double opponentAverageLevel,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var alreadyAwarded = _dbContext.XpAwards.Local.Any(award => IsSame(award, persona.Id, reason, sourceId))
            || await _dbContext.XpAwards.AnyAsync(
                award => award.PersonaId == persona.Id && award.Reason == reason && award.SourceId == sourceId,
                cancellationToken);
        if (alreadyAwarded)
        {
            return null;
        }

        var multiplier = XpRules.GetMultiplier(persona.Level, opponentAverageLevel);
        var award = new XpAward
        {
            Id = Guid.NewGuid(),
            PersonaId = persona.Id,
            Reason = reason,
            SourceId = sourceId,
            BaseAmount = baseAmount,
            Multiplier = multiplier,
            Amount = baseAmount * multiplier,
            PersonaLevel = persona.Level,
            OpponentAverageLevel = opponentAverageLevel,
            RuleVersion = XpRules.RuleVersion,
            AwardedUtc = now,
        };
        _dbContext.XpAwards.Add(award);

        var daily = await GetOrCreateDailyAsync(persona.Id, StatisticsPeriods.ToDay(now), cancellationToken);
        daily.Amount += award.Amount;
        persona.CurrentXp += award.Amount;
        persona.AllTimeXp += award.Amount;
        persona.Level = LevelCalculator.GetLevel(persona.CurrentXp);
        return award;
    }

    /// <summary>Applies decay: current XP is the sum of each day's XP times how much of it still counts.</summary>
    public async Task RecalculateCurrentXpAsync(Persona persona, DateOnly today, CancellationToken cancellationToken)
    {
        var earliest = today.AddDays(-XpRules.DecayDays);
        var dailies = await _dbContext.PersonaXpDailies
            .AsNoTracking()
            .Where(daily => daily.PersonaId == persona.Id && daily.Day > earliest)
            .ToListAsync(cancellationToken);
        persona.CurrentXp = Math.Round(
            dailies.Sum(daily => daily.Amount * XpRules.GetDecayFactor(today.DayNumber - daily.Day.DayNumber)),
            4);
        persona.Level = LevelCalculator.GetLevel(persona.CurrentXp);
    }

    /// <summary>Re-prices every award with the current rules and rebuilds the daily totals, all-time XP, current XP and level.</summary>
    public async Task RebalanceAsync(Persona persona, DateOnly today, CancellationToken cancellationToken)
    {
        var awards = await _dbContext.XpAwards.Where(award => award.PersonaId == persona.Id).ToListAsync(cancellationToken);
        foreach (var award in awards)
        {
            award.Multiplier = XpRules.GetMultiplier(award.PersonaLevel, award.OpponentAverageLevel);
            award.BaseAmount = award.Reason == XpAwardReason.SessionWon ? XpRules.SessionWonXp : XpRules.HandWonXp;
            award.Amount = award.BaseAmount * award.Multiplier;
            award.RuleVersion = XpRules.RuleVersion;
        }

        await _dbContext.PersonaXpDailies.Where(daily => daily.PersonaId == persona.Id).ExecuteDeleteAsync(cancellationToken);
        foreach (var group in awards.GroupBy(award => StatisticsPeriods.ToDay(award.AwardedUtc)))
        {
            _dbContext.PersonaXpDailies.Add(new PersonaXpDaily
            {
                Id = Guid.NewGuid(),
                PersonaId = persona.Id,
                Day = group.Key,
                Amount = group.Sum(award => award.Amount),
            });
        }

        persona.AllTimeXp = awards.Sum(award => award.Amount);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await RecalculateCurrentXpAsync(persona, today, cancellationToken);
    }

    private async Task<PersonaXpDaily> GetOrCreateDailyAsync(Guid personaId, DateOnly day, CancellationToken cancellationToken)
    {
        var daily = _dbContext.PersonaXpDailies.Local.FirstOrDefault(existing => existing.PersonaId == personaId && existing.Day == day)
            ?? await _dbContext.PersonaXpDailies.FirstOrDefaultAsync(existing => existing.PersonaId == personaId && existing.Day == day, cancellationToken);
        if (daily is null)
        {
            daily = new PersonaXpDaily { Id = Guid.NewGuid(), PersonaId = personaId, Day = day };
            _dbContext.PersonaXpDailies.Add(daily);
        }

        return daily;
    }

    private static bool IsSame(XpAward award, Guid personaId, XpAwardReason reason, Guid sourceId)
    {
        return award.PersonaId == personaId && award.Reason == reason && award.SourceId == sourceId;
    }
}
