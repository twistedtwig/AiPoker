using System.Reflection;
using AiPoker.Application.Statistics;
using AiPoker.Application.Tests.Support;
using AiPoker.Domain;
using AiPoker.Domain.Statistics;
using AiPoker.Games.Abstractions.Statistics;
using AiPoker.Games.TexasHoldem;
using AiPoker.Games.TexasHoldem.Statistics;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tests.Statistics;

/// <summary>
/// The roll-ups only store additive counters, so every week, month, year and all-time row must equal the straight sum
/// of the raw rows in that period — no rounding drift however the periods are compounded.
/// </summary>
public class PeriodRollUpTests
{
    private static readonly DateTimeOffset FirstDay = new(2024, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private TestDatabase _database = null!;
    private Guid _personaId;
    private Guid _tableId;

    [SetUp]
    public async Task SetUpAsync()
    {
        _database = await TestDatabase.CreateAsync();
        _personaId = Guid.NewGuid();
        _tableId = Guid.NewGuid();
        await using var dbContext = _database.CreateContext();
        dbContext.Areas.Add(new Area { Id = Area.PublicAreaId, Name = "Public", EarnsXp = true });
        dbContext.Tables.Add(new Table { Id = _tableId, Name = "Test", GameTypeId = TexasHoldemGameTypes.FixedLimitId, MaximumSeats = 6, Version = Guid.NewGuid() });
        await dbContext.SaveChangesAsync();
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        await _database.DisposeAsync();
    }

    [Test]
    public async Task RollUpAsync_GivenTwoYearsOfHands_EveryPeriodEqualsTheSumOfItsRawHands()
    {
        var random = new Random(1234);
        await AddHandResultsAsync(random, count: 700, dayRange: 730);

        await RollUpHandOutcomesAsync();

        await AssertOutcomePeriodsMatchRawAsync();
    }

    [Test]
    public async Task RollUpAsync_GivenLateHandsForEarlierDays_RecalculatesThoseDaysExactly()
    {
        var random = new Random(99);
        await AddHandResultsAsync(random, count: 200, dayRange: 400);
        await RollUpHandOutcomesAsync();

        await AddHandResultsAsync(random, count: 50, dayRange: 400);
        await RollUpHandOutcomesAsync();

        await AssertOutcomePeriodsMatchRawAsync();
        await using var dbContext = _database.CreateContext();
        (await dbContext.HandResults.CountAsync(result => !result.IsRolledUp)).ShouldBe(0);
    }

    [Test]
    public async Task RollUpAsync_GivenTexasHoldemFacts_AllTimeRowEqualsTheSumOfEveryFact()
    {
        var random = new Random(42);
        var expected = new TexasHoldemCounterSet();
        await using (var dbContext = _database.CreateContext())
        {
            for (var index = 0; index < 400; index++)
            {
                var completed = FirstDay.AddDays(random.Next(730)).AddMinutes(random.Next(1440));
                var fact = new TexasHoldemHandFact
                {
                    Id = Guid.NewGuid(),
                    HandId = Guid.NewGuid(),
                    PersonaId = _personaId,
                    GameTypeId = TexasHoldemGameTypes.FixedLimitId,
                    AreaId = Area.PublicAreaId,
                    CompletedUtc = completed,
                    Day = StatisticsPeriods.ToDay(completed),
                };
                FillRandomly(fact, random);
                expected.Add(fact);
                dbContext.TexasHoldemHandFacts.Add(fact);
            }

            await dbContext.SaveChangesAsync();
        }

        await using (var dbContext = _database.CreateContext())
        {
            await new TexasHoldemStatisticsModule(dbContext).RollUpAsync(_personaId, _database.Clock.GetUtcNow(), CancellationToken.None);
        }

        await using var verify = _database.CreateContext();
        var allTime = await verify.TexasHoldemPeriodStatistics.SingleAsync(row => row.PeriodType == StatisticsPeriodType.AllTime);
        AssertCountersEqual(allTime, expected);
        var yearTotal = new TexasHoldemCounterSet();
        foreach (var year in await verify.TexasHoldemPeriodStatistics.Where(row => row.PeriodType == StatisticsPeriodType.Year).ToListAsync())
        {
            yearTotal.Add(year);
        }

        AssertCountersEqual(yearTotal, expected);
    }

    private async Task AddHandResultsAsync(Random random, int count, int dayRange)
    {
        await using var dbContext = _database.CreateContext();
        for (var index = 0; index < count; index++)
        {
            var hand = new Hand { Id = Guid.NewGuid(), TableId = _tableId, HandNumber = random.Next(1, int.MaxValue), Status = HandStatus.Complete };
            var isWinner = random.Next(3) == 0;
            var pot = random.Next(2, 400);
            dbContext.Hands.Add(hand);
            dbContext.HandResults.Add(new HandResult
            {
                Id = Guid.NewGuid(),
                HandId = hand.Id,
                TableId = _tableId,
                GameTypeId = TexasHoldemGameTypes.FixedLimitId,
                AreaId = Area.PublicAreaId,
                EarnsXp = true,
                PersonaId = _personaId,
                IsWinner = isWinner,
                AmountWon = isWinner ? pot : 0,
                NetCredits = isWinner ? pot / 2 : -random.Next(0, 50),
                PotTotal = pot,
                PlayersAtStart = random.Next(2, 7),
                PlayersAtEnd = random.Next(1, 3),
                CreatedUtc = FirstDay.AddDays(random.Next(dayRange)).AddSeconds(random.Next(86400)),
            });
        }

        await dbContext.SaveChangesAsync();
    }

    private async Task RollUpHandOutcomesAsync()
    {
        await using var dbContext = _database.CreateContext();
        await new HandOutcomeStatistics(dbContext).RollUpAsync(_personaId, _database.Clock.GetUtcNow(), CancellationToken.None);
    }

    private async Task AssertOutcomePeriodsMatchRawAsync()
    {
        await using var dbContext = _database.CreateContext();
        var results = await dbContext.HandResults.AsNoTracking().ToListAsync();
        var rows = await dbContext.PersonaPeriodStatistics.AsNoTracking().ToListAsync();
        rows.Count(row => row.PeriodType == StatisticsPeriodType.AllTime).ShouldBe(1);
        rows.Count(row => row.PeriodType == StatisticsPeriodType.Day).ShouldBe(results.Select(result => StatisticsPeriods.ToDay(result.CreatedUtc)).Distinct().Count());

        foreach (var row in rows)
        {
            var periodEnd = StatisticsPeriods.GetPeriodEnd(row.PeriodType, row.PeriodStart);
            var expected = new ExpectedOutcomes();
            foreach (var result in results.Where(result => StatisticsPeriods.ToDay(result.CreatedUtc) >= row.PeriodStart && StatisticsPeriods.ToDay(result.CreatedUtc) < periodEnd))
            {
                expected.AddHand(result);
            }

            row.HandsPlayed.ShouldBe(expected.HandsPlayed, $"{row.PeriodType} {row.PeriodStart}");
            row.HandsWon.ShouldBe(expected.HandsWon);
            row.HandsLost.ShouldBe(expected.HandsLost);
            row.SumPotSize.ShouldBe(expected.SumPotSize);
            row.SumAmountWon.ShouldBe(expected.SumAmountWon);
            row.SumNetCredits.ShouldBe(expected.SumNetCredits);
            row.SumPlayersAtStart.ShouldBe(expected.SumPlayersAtStart);
            row.SumPlayersAtEnd.ShouldBe(expected.SumPlayersAtEnd);
            row.LargestPotWon.ShouldBe(expected.LargestPotWon);
        }
    }

    private static void FillRandomly(TexasHoldemCounters counters, Random random)
    {
        foreach (var property in CounterProperties())
        {
            if (property.PropertyType == typeof(int))
            {
                property.SetValue(counters, random.Next(0, 2));
            }
            else
            {
                property.SetValue(counters, (long)random.Next(-50, 100));
            }
        }
    }

    private static void AssertCountersEqual(TexasHoldemCounters actual, TexasHoldemCounters expected)
    {
        foreach (var property in CounterProperties())
        {
            property.GetValue(actual).ShouldBe(property.GetValue(expected), property.Name);
        }
    }

    private static IEnumerable<PropertyInfo> CounterProperties()
    {
        return typeof(TexasHoldemCounters).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.DeclaringType == typeof(TexasHoldemCounters) && property.CanWrite);
    }

    private sealed class ExpectedOutcomes : HandOutcomeCounters;
}
