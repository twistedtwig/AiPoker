using AiPoker.Contracts.Progression;
using HoH.Architecture.CQRS.Query;

namespace AiPoker.Application.Progression.FindRankings;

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
