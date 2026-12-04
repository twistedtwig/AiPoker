using AiPoker.Web.Tables;

namespace AiPoker.Web.Tests.Tables;

public class RefreshCoalescerTests
{
    [Test]
    public async Task RequestAsync_GivenRequestsWhileRunning_RunsOnceMoreAfterwards()
    {
        var runs = 0;
        var firstRunCanFinish = new TaskCompletionSource();
        var coalescer = new RefreshCoalescer(async () =>
        {
            runs++;
            if (runs == 1)
            {
                await firstRunCanFinish.Task;
            }
        });

        var first = coalescer.RequestAsync();
        await coalescer.RequestAsync();
        await coalescer.RequestAsync();
        firstRunCanFinish.SetResult();
        await first;

        runs.ShouldBe(2);
    }

    [Test]
    public async Task RequestAsync_GivenSequentialRequests_RunsEachTime()
    {
        var runs = 0;
        var coalescer = new RefreshCoalescer(() =>
        {
            runs++;
            return Task.CompletedTask;
        });

        await coalescer.RequestAsync();
        await coalescer.RequestAsync();

        runs.ShouldBe(2);
    }

    [Test]
    public async Task RequestAsync_GivenRefreshThrows_AllowsLaterRequests()
    {
        var runs = 0;
        var coalescer = new RefreshCoalescer(() =>
        {
            runs++;
            return runs == 1 ? Task.FromException(new InvalidOperationException()) : Task.CompletedTask;
        });

        await Should.ThrowAsync<InvalidOperationException>(coalescer.RequestAsync);
        await coalescer.RequestAsync();

        runs.ShouldBe(2);
    }
}
