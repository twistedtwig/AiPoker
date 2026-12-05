using AiPoker.Application.Tests.Support;
using AiPoker.Domain;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tests.Accounts;

public class AccountConcurrencyTests
{
    private TestDatabase _database = null!;

    [SetUp]
    public async Task SetUpAsync()
    {
        _database = await TestDatabase.CreateAsync();
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        await _database.DisposeAsync();
    }

    [Test]
    public async Task SaveChangesAsync_GivenTwoBuyInsFromTheSameBalance_RejectsTheSecond()
    {
        var accountId = Guid.NewGuid();
        await using (var setup = _database.CreateContext())
        {
            setup.Accounts.Add(new Account { Id = accountId, DisplayName = "Ann", CurrentCredits = 500, CreatedUtc = _database.Clock.GetUtcNow() });
            await setup.SaveChangesAsync();
        }

        await using var firstTable = _database.CreateContext();
        await using var secondTable = _database.CreateContext();
        var first = await firstTable.Accounts.SingleAsync(account => account.Id == accountId);
        var second = await secondTable.Accounts.SingleAsync(account => account.Id == accountId);
        firstTable.CreditTransactions.Add(first.MoveCreditsToTable(Guid.NewGuid(), 500, Guid.NewGuid(), _database.Clock.GetUtcNow()));
        secondTable.CreditTransactions.Add(second.MoveCreditsToTable(Guid.NewGuid(), 500, Guid.NewGuid(), _database.Clock.GetUtcNow()));

        await firstTable.SaveChangesAsync();

        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => secondTable.SaveChangesAsync());
        await using var check = _database.CreateContext();
        (await check.Accounts.SingleAsync(account => account.Id == accountId)).CurrentCredits.ShouldBe(0);
        (await check.CreditTransactions.CountAsync(transaction => transaction.AccountId == accountId)).ShouldBe(1);
    }
}
