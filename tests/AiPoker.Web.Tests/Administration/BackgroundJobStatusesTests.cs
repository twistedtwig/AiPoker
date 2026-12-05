using AiPoker.Web.Administration;

namespace AiPoker.Web.Tests.Administration;

public class BackgroundJobStatusesTests
{
    [TestCase("Failed", true)]
    [TestCase("Cancelled", true)]
    [TestCase("failed", true)]
    [TestCase("Scheduled", false)]
    [TestCase("Running", false)]
    [TestCase("Succeeded", false)]
    public void CanRetry_GivenStatus_AllowsOnlyFailedOrCancelled(string status, bool expected)
    {
        BackgroundJobStatuses.CanRetry(status).ShouldBe(expected);
    }

    [TestCase("Scheduled", true)]
    [TestCase("Running", false)]
    [TestCase("Failed", false)]
    public void CanCancel_GivenStatus_AllowsOnlyScheduled(string status, bool expected)
    {
        BackgroundJobStatuses.CanCancel(status).ShouldBe(expected);
    }
}
