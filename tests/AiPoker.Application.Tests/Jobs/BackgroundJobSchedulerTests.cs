using AiPoker.Application.Jobs;
using AiPoker.Application.Tests.Support;
using AiPoker.Domain.Jobs;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tests.Jobs;

public class BackgroundJobSchedulerTests
{
    private const string JobType = "TestJob";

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
    public async Task EnqueueAsync_GivenSameJobTwice_CreatesTwoImmediateJobs()
    {
        var parameter = Guid.NewGuid();

        await ScheduleAsync(scheduler => scheduler.EnqueueAsync(JobType, parameter, CancellationToken.None));
        await ScheduleAsync(scheduler => scheduler.EnqueueAsync(JobType, parameter, CancellationToken.None));

        var jobs = await FindJobsAsync();
        jobs.Count.ShouldBe(2);
        jobs.ShouldAllBe(job => job.Kind == BackgroundJobKind.Immediate && job.RunAtUtc == _database.Clock.GetUtcNow() && job.DeduplicationKey == null);
    }

    [Test]
    public async Task ScheduleDelayedAsync_GivenJobAlreadyWaiting_DoesNotCreateAnotherOrPushTheStart()
    {
        var parameter = Guid.NewGuid();
        var firstRequest = _database.Clock.GetUtcNow();
        await ScheduleAsync(scheduler => scheduler.ScheduleDelayedAsync(JobType, parameter, TimeSpan.FromSeconds(60), CancellationToken.None));

        _database.Clock.Advance(TimeSpan.FromSeconds(30));
        await ScheduleAsync(scheduler => scheduler.ScheduleDelayedAsync(JobType, parameter, TimeSpan.FromSeconds(60), CancellationToken.None));

        var job = (await FindJobsAsync()).ShouldHaveSingleItem();
        job.RunAtUtc.ShouldBe(firstRequest.AddSeconds(60));
        job.RequestCount.ShouldBe(2);
    }

    [Test]
    public async Task ScheduleDebouncedAsync_GivenRepeatedRequests_PushesTheStartEachTime()
    {
        var parameter = Guid.NewGuid();
        await ScheduleAsync(scheduler => scheduler.ScheduleDebouncedAsync(JobType, parameter, TimeSpan.FromSeconds(60), null, CancellationToken.None));

        _database.Clock.Advance(TimeSpan.FromSeconds(45));
        await ScheduleAsync(scheduler => scheduler.ScheduleDebouncedAsync(JobType, parameter, TimeSpan.FromSeconds(60), null, CancellationToken.None));

        var job = (await FindJobsAsync()).ShouldHaveSingleItem();
        job.RunAtUtc.ShouldBe(_database.Clock.GetUtcNow().AddSeconds(60));
        job.RequestCount.ShouldBe(2);
    }

    [Test]
    public async Task ScheduleDebouncedAsync_GivenMaximumDelay_NeverPushesPastTheCap()
    {
        var parameter = Guid.NewGuid();
        var firstRequest = _database.Clock.GetUtcNow();
        for (var request = 0; request < 10; request++)
        {
            await ScheduleAsync(scheduler => scheduler.ScheduleDebouncedAsync(JobType, parameter, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(30), CancellationToken.None));
            _database.Clock.Advance(TimeSpan.FromMinutes(4));
        }

        var job = (await FindJobsAsync()).ShouldHaveSingleItem();
        job.LatestRunAtUtc.ShouldBe(firstRequest.AddMinutes(30));
        job.RunAtUtc.ShouldBe(firstRequest.AddMinutes(30));
        job.RequestCount.ShouldBe(10);
    }

    [Test]
    public async Task ScheduleDebouncedAsync_GivenDifferentParameters_CreatesSeparateJobs()
    {
        await ScheduleAsync(scheduler => scheduler.ScheduleDebouncedAsync(JobType, Guid.NewGuid(), TimeSpan.FromSeconds(60), null, CancellationToken.None));
        _database.Clock.Advance(TimeSpan.FromSeconds(30));
        await ScheduleAsync(scheduler => scheduler.ScheduleDebouncedAsync(JobType, Guid.NewGuid(), TimeSpan.FromSeconds(60), null, CancellationToken.None));

        var jobs = await FindJobsAsync();
        jobs.Count.ShouldBe(2);
        jobs.Select(job => job.RunAtUtc).Distinct().Count().ShouldBe(2);
    }

    [Test]
    public async Task ScheduleDebouncedAsync_GivenNoParameter_SharesOneJobWhoeverAsks()
    {
        await ScheduleAsync(scheduler => scheduler.ScheduleDebouncedAsync(JobType, null, TimeSpan.FromSeconds(60), null, CancellationToken.None));
        await ScheduleAsync(scheduler => scheduler.ScheduleDebouncedAsync(JobType, null, TimeSpan.FromSeconds(60), null, CancellationToken.None));

        var job = (await FindJobsAsync()).ShouldHaveSingleItem();
        job.ParameterKey.ShouldBe(BackgroundJob.NoParameterKey);
        job.RequestCount.ShouldBe(2);
    }

    [Test]
    public async Task ScheduleDebouncedAsync_GivenTwoRequestsInOneUnitOfWork_MergesThem()
    {
        var parameter = Guid.NewGuid();

        await ScheduleAsync(async scheduler =>
        {
            await scheduler.ScheduleDebouncedAsync(JobType, parameter, TimeSpan.FromSeconds(60), null, CancellationToken.None);
            await scheduler.ScheduleDebouncedAsync(JobType, parameter, TimeSpan.FromSeconds(60), null, CancellationToken.None);
        });

        (await FindJobsAsync()).ShouldHaveSingleItem().RequestCount.ShouldBe(2);
    }

    [Test]
    public async Task ScheduleDebouncedAsync_GivenWaitingJobAlreadyStarted_CreatesAFreshJob()
    {
        var parameter = Guid.NewGuid();
        await ScheduleAsync(scheduler => scheduler.ScheduleDebouncedAsync(JobType, parameter, TimeSpan.FromSeconds(60), null, CancellationToken.None));
        await using (var dbContext = _database.CreateContext())
        {
            var job = await dbContext.BackgroundJobs.SingleAsync();
            job.Status = BackgroundJobStatus.Running;
            job.DeduplicationKey = null;
            await dbContext.SaveChangesAsync();
        }

        await ScheduleAsync(scheduler => scheduler.ScheduleDebouncedAsync(JobType, parameter, TimeSpan.FromSeconds(60), null, CancellationToken.None));

        var jobs = await FindJobsAsync();
        jobs.Count.ShouldBe(2);
        jobs.Count(job => job.Status == BackgroundJobStatus.Scheduled).ShouldBe(1);
    }

    [Test]
    public async Task SaveChangesAsync_GivenTwoServersScheduleTheSameJob_RejectsTheSecond()
    {
        var parameter = Guid.NewGuid();
        await using var first = _database.CreateContext();
        await using var second = _database.CreateContext();
        await _database.CreateScheduler(first).ScheduleDebouncedAsync(JobType, parameter, TimeSpan.FromSeconds(60), null, CancellationToken.None);
        await _database.CreateScheduler(second).ScheduleDebouncedAsync(JobType, parameter, TimeSpan.FromSeconds(60), null, CancellationToken.None);

        await first.SaveChangesAsync();

        await Should.ThrowAsync<DbUpdateException>(() => second.SaveChangesAsync());
    }

    private async Task ScheduleAsync(Func<IBackgroundJobScheduler, Task> schedule)
    {
        await using var dbContext = _database.CreateContext();
        await schedule(_database.CreateScheduler(dbContext));
        await dbContext.SaveChangesAsync();
    }

    private async Task<List<BackgroundJob>> FindJobsAsync()
    {
        await using var dbContext = _database.CreateContext();
        return await dbContext.BackgroundJobs.AsNoTracking().ToListAsync();
    }
}
