using AiPoker.Application.Progression;
using AiPoker.Application.Tests.Support;
using AiPoker.Domain;
using AiPoker.Domain.Progression;
using AiPoker.Games.Abstractions.Statistics;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tests.Progression;

public class XpServiceTests
{
    private TestDatabase _database = null!;
    private Guid _personaId;

    [SetUp]
    public async Task SetUpAsync()
    {
        _database = await TestDatabase.CreateAsync();
        _personaId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        await using var dbContext = _database.CreateContext();
        dbContext.Accounts.Add(new Account { Id = accountId, DisplayName = "Player" });
        dbContext.Personas.Add(new Persona { Id = _personaId, AccountId = accountId, Name = "Player", Level = 1 });
        await dbContext.SaveChangesAsync();
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        await _database.DisposeAsync();
    }

    [Test]
    public async Task AwardAsync_GivenSameSourceTwice_AwardsOnlyOnce()
    {
        var handId = Guid.NewGuid();

        await AwardAsync(XpAwardReason.HandWon, handId, 1, opponentAverageLevel: 1);
        await AwardAsync(XpAwardReason.HandWon, handId, 1, opponentAverageLevel: 1);

        await using var dbContext = _database.CreateContext();
        (await dbContext.XpAwards.CountAsync()).ShouldBe(1);
        (await dbContext.Personas.SingleAsync()).AllTimeXp.ShouldBe(1m);
    }

    [Test]
    public async Task AwardAsync_GivenMuchStrongerOpponents_AddsFiftyPercentAndLevelsUp()
    {
        await AwardAsync(XpAwardReason.SessionWon, Guid.NewGuid(), 50, opponentAverageLevel: 1);
        await AwardAsync(XpAwardReason.SessionWon, Guid.NewGuid(), 50, opponentAverageLevel: 4);

        await using var dbContext = _database.CreateContext();
        var persona = await dbContext.Personas.SingleAsync();
        persona.CurrentXp.ShouldBe(125m);
        persona.AllTimeXp.ShouldBe(125m);
        persona.Level.ShouldBe(2);
        (await dbContext.PersonaXpDailies.SingleAsync()).Amount.ShouldBe(125m);
        (await dbContext.XpAwards.SingleAsync(award => award.Multiplier == 1.5m)).Amount.ShouldBe(75m);
    }

    [Test]
    public async Task AwardAsync_GivenMuchWeakerOpponents_GivesTenPercentWithoutRoundingAway()
    {
        await using (var dbContext = _database.CreateContext())
        {
            var persona = await dbContext.Personas.SingleAsync();
            persona.CurrentXp = 1300;
            persona.Level = 5;
            await dbContext.SaveChangesAsync();
        }

        for (var hand = 0; hand < 10; hand++)
        {
            await AwardAsync(XpAwardReason.HandWon, Guid.NewGuid(), 1, opponentAverageLevel: 1);
        }

        await using var verify = _database.CreateContext();
        (await verify.Personas.SingleAsync()).AllTimeXp.ShouldBe(1m);
    }

    [Test]
    public async Task RecalculateCurrentXpAsync_GivenXpOfDifferentAges_DecaysEachDayAndDropsTheLevel()
    {
        var today = StatisticsPeriods.ToDay(_database.Clock.GetUtcNow());
        await using (var dbContext = _database.CreateContext())
        {
            dbContext.PersonaXpDailies.Add(new PersonaXpDaily { Id = Guid.NewGuid(), PersonaId = _personaId, Day = today, Amount = 50 });
            dbContext.PersonaXpDailies.Add(new PersonaXpDaily { Id = Guid.NewGuid(), PersonaId = _personaId, Day = today.AddDays(-73), Amount = 100 });
            dbContext.PersonaXpDailies.Add(new PersonaXpDaily { Id = Guid.NewGuid(), PersonaId = _personaId, Day = today.AddDays(-365), Amount = 1000 });
            var persona = await dbContext.Personas.SingleAsync();
            persona.CurrentXp = 1150;
            persona.Level = 4;
            await dbContext.SaveChangesAsync();
        }

        await using (var dbContext = _database.CreateContext())
        {
            var persona = await dbContext.Personas.SingleAsync();
            await new XpService(dbContext).RecalculateCurrentXpAsync(persona, today, CancellationToken.None);
            await dbContext.SaveChangesAsync();
        }

        await using var verify = _database.CreateContext();
        var updated = await verify.Personas.SingleAsync();
        updated.CurrentXp.ShouldBe(130m);
        updated.Level.ShouldBe(2);
    }

    [Test]
    public async Task SaveChangesAsync_GivenTwoUpdatesFromTheSameStartingPoint_RejectsTheSecond()
    {
        await using var first = _database.CreateContext();
        await using var second = _database.CreateContext();
        var firstCopy = await first.Personas.SingleAsync();
        var secondCopy = await second.Personas.SingleAsync();

        firstCopy.AllTimeXp += 1;
        await first.SaveChangesAsync();
        secondCopy.AllTimeXp += 1;

        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    private async Task AwardAsync(XpAwardReason reason, Guid sourceId, int baseAmount, double opponentAverageLevel)
    {
        await using var dbContext = _database.CreateContext();
        var persona = await dbContext.Personas.SingleAsync();
        await new XpService(dbContext).AwardAsync(persona, reason, sourceId, baseAmount, opponentAverageLevel, _database.Clock.GetUtcNow(), CancellationToken.None);
        await dbContext.SaveChangesAsync();
    }
}
