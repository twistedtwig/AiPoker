using System.Collections.Concurrent;
using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using AiPoker.Application.Tests.Support;
using AiPoker.Domain.Jobs;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Results = AiPoker.Application.Common.Results;

namespace AiPoker.Application.Tests.Jobs;

public class BackgroundJobRunnerTests
{
    private TestDatabase _database = null!;
    private RecordingJobHandler _handler = null!;
    private RecordingJobHandler _failingHandler = null!;
    private CallbackJobHandler _callbackHandler = null!;

    [SetUp]
    public async Task SetUpAsync()
    {
        _handler = new RecordingJobHandler("Recording", succeed: true);
        _failingHandler = new RecordingJobHandler("Failing", succeed: false);
        _callbackHandler = new CallbackJobHandler();
        _database = await TestDatabase.CreateAsync(services =>
        {
            services.AddSingleton<IBackgroundJobHandler>(_handler);
            services.AddSingleton<IBackgroundJobHandler>(_failingHandler);
            services.AddSingleton<IBackgroundJobHandler>(_callbackHandler);
        });
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        await _database.DisposeAsync();
    }

    [Test]
    public async Task RunDueJobsAsync_GivenDueJob_RunsItWithItsParameterAndMarksItSucceeded()
    {
        var parameter = Guid.NewGuid();
        await ScheduleAsync(scheduler => scheduler.EnqueueAsync(_handler.JobType, parameter, CancellationToken.None));

        var processed = await RunAsync();

        processed.ShouldBe(1);
        _handler.Parameters.ShouldBe([parameter]);
        var job = await GetSingleJobAsync();
        job.Status.ShouldBe(BackgroundJobStatus.Succeeded);
        job.Attempts.ShouldBe(1);
        job.CompletedUtc.ShouldBe(_database.Clock.GetUtcNow());
        job.LockedBy.ShouldBeNull();
    }

    [Test]
    public async Task RunDueJobsAsync_GivenJobNotYetDue_LeavesItWaiting()
    {
        await ScheduleAsync(scheduler => scheduler.ScheduleDelayedAsync(_handler.JobType, null, TimeSpan.FromMinutes(5), CancellationToken.None));

        var processed = await RunAsync();

        processed.ShouldBe(0);
        (await GetSingleJobAsync()).Status.ShouldBe(BackgroundJobStatus.Scheduled);
    }

    [Test]
    public async Task RunDueJobsAsync_GivenDebouncedJobPushedBack_RunsOnlyOnceRequestsStop()
    {
        var parameter = Guid.NewGuid();
        for (var request = 0; request < 3; request++)
        {
            await ScheduleAsync(scheduler => scheduler.ScheduleDebouncedAsync(_handler.JobType, parameter, TimeSpan.FromSeconds(60), null, CancellationToken.None));
            _database.Clock.Advance(TimeSpan.FromSeconds(40));
            (await RunAsync()).ShouldBe(0);
        }

        _database.Clock.Advance(TimeSpan.FromSeconds(20));

        (await RunAsync()).ShouldBe(1);
        _handler.Parameters.ShouldBe([parameter]);
    }

    [Test]
    public async Task RunDueJobsAsync_GivenFailingJob_RetriesWithGrowingDelayThenMarksItFailed()
    {
        await ScheduleAsync(scheduler => scheduler.EnqueueAsync(_failingHandler.JobType, null, CancellationToken.None));

        await RunAsync();
        var afterFirstAttempt = await GetSingleJobAsync();
        afterFirstAttempt.Status.ShouldBe(BackgroundJobStatus.Scheduled);
        afterFirstAttempt.RunAtUtc.ShouldBe(_database.Clock.GetUtcNow().AddSeconds(10));
        afterFirstAttempt.Error.ShouldBe("Always fails.");

        _database.Clock.Advance(TimeSpan.FromSeconds(10));
        await RunAsync();
        (await GetSingleJobAsync()).RunAtUtc.ShouldBe(_database.Clock.GetUtcNow().AddSeconds(20));

        _database.Clock.Advance(TimeSpan.FromSeconds(20));
        await RunAsync();
        var failed = await GetSingleJobAsync();
        failed.Status.ShouldBe(BackgroundJobStatus.Failed);
        failed.Attempts.ShouldBe(3);
        _failingHandler.Parameters.Count.ShouldBe(3);
    }

    [Test]
    public async Task RunDueJobsAsync_GivenUnknownJobType_RecordsTheReason()
    {
        await ScheduleAsync(scheduler => scheduler.EnqueueAsync("NobodyHandlesThis", null, CancellationToken.None));

        await RunAsync();

        (await GetSingleJobAsync()).Error.ShouldBe("No handler is registered for job type 'NobodyHandlesThis'.");
    }

    [Test]
    public async Task RunDueJobsAsync_GivenJobWhoseWorkerDied_TakesItOverOnceTheLeaseExpires()
    {
        await ScheduleAsync(scheduler => scheduler.EnqueueAsync(_handler.JobType, null, CancellationToken.None));
        await using (var dbContext = _database.CreateContext())
        {
            var job = await dbContext.BackgroundJobs.SingleAsync();
            job.Status = BackgroundJobStatus.Running;
            job.LockedBy = "crashed-worker";
            job.LockedUntilUtc = _database.Clock.GetUtcNow().AddSeconds(60);
            job.Attempts = 1;
            await dbContext.SaveChangesAsync();
        }

        (await RunAsync()).ShouldBe(0);
        _database.Clock.Advance(TimeSpan.FromSeconds(61));
        (await RunAsync()).ShouldBe(1);

        var finished = await GetSingleJobAsync();
        finished.Status.ShouldBe(BackgroundJobStatus.Succeeded);
        finished.Attempts.ShouldBe(2);
    }

    [Test]
    public async Task RunDueJobsAsync_GivenClaimLostWhileRunning_DiscardsThisWorkersResult()
    {
        _callbackHandler.Run = async () =>
        {
            await using var dbContext = _database.CreateContext();
            var claimed = await dbContext.BackgroundJobs.SingleAsync();
            claimed.LockedBy = "other-worker";
            claimed.Version = Guid.NewGuid();
            await dbContext.SaveChangesAsync();
            return Results.Failure(FailureKind.Conflict, "This worker's late result.");
        };
        await ScheduleAsync(scheduler => scheduler.EnqueueAsync(_callbackHandler.JobType, null, CancellationToken.None));

        await RunAsync();

        var job = await GetSingleJobAsync();
        job.Status.ShouldBe(BackgroundJobStatus.Running);
        job.LockedBy.ShouldBe("other-worker");
        job.Error.ShouldBeNull();
    }

    [Test]
    public async Task RunDueJobsAsync_GivenVeryLongError_StoresItCutToTheColumnLength()
    {
        _callbackHandler.Run = () => Task.FromResult(Results.Failure(FailureKind.Conflict, new string('x', 5000)));
        await ScheduleAsync(scheduler => scheduler.EnqueueAsync(_callbackHandler.JobType, null, CancellationToken.None));

        await RunAsync();

        var job = await GetSingleJobAsync();
        job.Status.ShouldBe(BackgroundJobStatus.Scheduled);
        job.Error!.Length.ShouldBe(BackgroundJob.MaximumErrorLength);
    }

    [Test]
    public async Task RunDueJobsAsync_GivenDueRecurringJob_CreatesOneJobAndMovesToTheNextOccurrence()
    {
        await using (var dbContext = _database.CreateContext())
        {
            dbContext.RecurringJobs.Add(new RecurringJob
            {
                Id = Guid.NewGuid(),
                Name = "Every hour",
                JobType = _handler.JobType,
                CronExpression = "0 * * * *",
                IsEnabled = true,
                NextRunUtc = _database.Clock.GetUtcNow(),
                Version = Guid.NewGuid(),
            });
            await dbContext.SaveChangesAsync();
        }

        (await RunAsync()).ShouldBe(1);
        (await RunAsync()).ShouldBe(0);

        await using var verify = _database.CreateContext();
        var recurring = await verify.RecurringJobs.SingleAsync();
        recurring.NextRunUtc.ShouldBe(_database.Clock.GetUtcNow().AddHours(1));
        recurring.LastJobId.ShouldNotBeNull();
        (await verify.BackgroundJobs.SingleAsync()).Kind.ShouldBe(BackgroundJobKind.Recurring);
    }

    [Test]
    public async Task RunDueJobsAsync_GivenTwoWorkersAtOnce_RunsEveryJobExactlyOnce()
    {
        for (var index = 0; index < 20; index++)
        {
            var parameter = Guid.NewGuid();
            await ScheduleAsync(scheduler => scheduler.EnqueueAsync(_handler.JobType, parameter, CancellationToken.None));
        }

        var runner = _database.Services.GetRequiredService<BackgroundJobRunner>();
        await Task.WhenAll(
            Task.Run(() => runner.RunUntilIdleAsync("worker-one", CancellationToken.None)),
            Task.Run(() => runner.RunUntilIdleAsync("worker-two", CancellationToken.None)));

        _handler.Parameters.Count.ShouldBe(20);
        _handler.Parameters.Distinct().Count().ShouldBe(20);
        await using var verify = _database.CreateContext();
        (await verify.BackgroundJobs.CountAsync(job => job.Status == BackgroundJobStatus.Succeeded)).ShouldBe(20);
    }

    [TestCase("0 * * * *", "2026-06-15T12:30:00Z", "2026-06-15T13:00:00Z")]
    [TestCase("5 0 * * *", "2026-06-15T12:30:00Z", "2026-06-16T00:05:00Z")]
    [TestCase("30 3 * * *", "2026-06-15T03:30:00Z", "2026-06-16T03:30:00Z")]
    public void GetNextOccurrence_GivenCronExpression_ReturnsNextUtcTime(string cron, string after, string expected)
    {
        BackgroundJobRunner.GetNextOccurrence(cron, DateTimeOffset.Parse(after)).ShouldBe(DateTimeOffset.Parse(expected));
    }

    private async Task<int> RunAsync()
    {
        return await _database.Services.GetRequiredService<BackgroundJobRunner>().RunDueJobsAsync("test-worker", CancellationToken.None);
    }

    private async Task ScheduleAsync(Func<IBackgroundJobScheduler, Task> schedule)
    {
        await using var dbContext = _database.CreateContext();
        await schedule(_database.CreateScheduler(dbContext));
        await dbContext.SaveChangesAsync();
    }

    private async Task<BackgroundJob> GetSingleJobAsync()
    {
        await using var dbContext = _database.CreateContext();
        return await dbContext.BackgroundJobs.AsNoTracking().SingleAsync();
    }

    private sealed class RecordingJobHandler(string jobType, bool succeed) : IBackgroundJobHandler
    {
        private readonly ConcurrentQueue<Guid?> _parameters = new();

        public string JobType { get; } = jobType;

        public IReadOnlyList<Guid?> Parameters => _parameters.ToList();

        public Task<ICommandResult> RunAsync(Guid? parameter, CancellationToken cancellationToken)
        {
            _parameters.Enqueue(parameter);
            return Task.FromResult(succeed ? Results.Success() : Results.Failure(FailureKind.Conflict, "Always fails."));
        }
    }

    private sealed class CallbackJobHandler : IBackgroundJobHandler
    {
        public string JobType => "Callback";

        public Func<Task<ICommandResult>> Run { get; set; } = () => Task.FromResult(Results.Success());

        public Task<ICommandResult> RunAsync(Guid? parameter, CancellationToken cancellationToken)
        {
            return Run();
        }
    }
}
