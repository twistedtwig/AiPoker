using AiPoker.Contracts.Admin;
using AiPoker.Web.Api;
using AiPoker.Web.Components.Pages.Admin;
using Microsoft.Extensions.DependencyInjection;

namespace AiPoker.Web.Tests.Components;

public class AdminJobsPageTests : ComponentTestBase
{
    private static readonly Guid FailedJobId = Guid.Parse("8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0301");
    private static readonly Guid ScheduledJobId = Guid.Parse("8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0302");

    private Mock<IAiPokerApiClient> _api = null!;

    [SetUp]
    public void SetUp()
    {
        _api = new Mock<IAiPokerApiClient>();
        Context.Services.AddSingleton(_api.Object);
        var recurring = new RecurringJobDto(Guid.NewGuid(), "Statistics", "RecalculateStatistics", "*/5 * * * *", true, new DateTimeOffset(2026, 1, 1, 12, 5, 0, TimeSpan.Zero), null, null);
        _api.Setup(api => api.GetJobOverviewAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResult<BackgroundJobOverviewDto>.Succeeded(new BackgroundJobOverviewDto(4, 1, 120, 2, 3, [recurring])));
        SetUpJobs(40,
            Job(FailedJobId, "Failed", "NullReferenceException at Statistics"),
            Job(ScheduledJobId, "Scheduled", null),
            Job(Guid.NewGuid(), "Succeeded", null));
    }

    [Test]
    public void Render_GivenOverview_ShowsCountsAndRecurringJobs()
    {
        var page = Render<AdminJobs>();

        page.WaitForAssertion(() => page.FindAll(".job-count").Count.ShouldBe(5));
        page.FindAll(".job-count-value").Select(count => count.TextContent).ShouldBe(["4", "1", "120", "2", "3"]);
        var recurring = page.Find(".recurring-job");
        recurring.TextContent.ShouldContain("Statistics");
        recurring.TextContent.ShouldContain("*/5 * * * *");
        recurring.TextContent.ShouldContain("2026-01-01 12:05");
    }

    [Test]
    public void Render_GivenJobs_ShowsErrorAndOnlyAllowedButtons()
    {
        var page = Render<AdminJobs>();

        page.WaitForAssertion(() => page.FindAll(".job-row").Count.ShouldBe(3));
        page.Find(".job-error").TextContent.ShouldContain("NullReferenceException");
        page.FindAll(".retry-job").Count.ShouldBe(1);
        page.Find($"[data-job-id='{FailedJobId}'] .retry-job").ShouldNotBeNull();
        page.FindAll(".cancel-job").Count.ShouldBe(1);
        page.Find($"[data-job-id='{ScheduledJobId}'] .cancel-job").ShouldNotBeNull();
        page.Find(".pager-status").TextContent.ShouldContain("Page 1 of 2");
    }

    [Test]
    public void ClickRetry_GivenFailedJob_RetriesAndReloads()
    {
        _api.Setup(api => api.RetryJobAsync(FailedJobId, It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult.Succeeded());
        var page = Render<AdminJobs>();
        page.WaitForAssertion(() => page.FindAll(".retry-job").Count.ShouldBe(1));
        _api.Invocations.Clear();

        page.Find(".retry-job").Click();

        _api.Verify(api => api.RetryJobAsync(FailedJobId, It.IsAny<CancellationToken>()), Times.Once);
        _api.Verify(api => api.GetJobOverviewAsync(It.IsAny<CancellationToken>()), Times.Once);
        _api.Verify(api => api.FindJobsAsync(null, null, 1, AdminJobs.PageSize, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void ClickCancel_GivenScheduledJob_CancelsIt()
    {
        _api.Setup(api => api.CancelJobAsync(ScheduledJobId, It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult.Succeeded());
        var page = Render<AdminJobs>();
        page.WaitForAssertion(() => page.FindAll(".cancel-job").Count.ShouldBe(1));

        page.Find(".cancel-job").Click();

        _api.Verify(api => api.CancelJobAsync(ScheduledJobId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void ChangeStatus_GivenFailed_FiltersJobs()
    {
        var page = Render<AdminJobs>();
        page.WaitForAssertion(() => page.FindAll(".job-row").Count.ShouldBe(3));

        page.Find("#job-status").Change("Failed");

        _api.Verify(api => api.FindJobsAsync("Failed", null, 1, AdminJobs.PageSize, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void ClickNext_GivenSecondPage_LoadsIt()
    {
        var page = Render<AdminJobs>();
        page.WaitForAssertion(() => page.FindAll(".pager-next").Count.ShouldBe(1));

        page.Find(".pager-next").Click();

        _api.Verify(api => api.FindJobsAsync(null, null, 2, AdminJobs.PageSize, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Render_GivenNoJobs_ShowsEmptyState()
    {
        SetUpJobs(0);

        var page = Render<AdminJobs>();

        page.WaitForAssertion(() => page.Find(".jobs-empty").TextContent.ShouldContain("No jobs"));
    }

    private void SetUpJobs(int totalCount, params BackgroundJobDto[] jobs)
    {
        _api.Setup(api => api.FindJobsAsync(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string? _, string? _, int page, int pageSize, CancellationToken _) =>
                ApiResult<PagedResult<BackgroundJobDto>>.Succeeded(new PagedResult<BackgroundJobDto>(jobs, page, pageSize, totalCount)));
    }

    private static BackgroundJobDto Job(Guid jobId, string status, string? error)
    {
        var now = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        return new BackgroundJobDto(jobId, "RecalculateStatistics", "persona-1", "OneOff", status, now, now, null, 1, 1, 3, null, null, null, error);
    }
}
