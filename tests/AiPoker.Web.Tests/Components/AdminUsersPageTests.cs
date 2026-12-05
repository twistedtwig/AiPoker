using AiPoker.Contracts.Admin;
using AiPoker.Web.Api;
using AiPoker.Web.Components.Pages.Admin;
using Microsoft.Extensions.DependencyInjection;

namespace AiPoker.Web.Tests.Components;

public class AdminUsersPageTests : ComponentTestBase
{
    private Mock<IAiPokerApiClient> _api = null!;

    [SetUp]
    public void SetUp()
    {
        _api = new Mock<IAiPokerApiClient>();
        Context.Services.AddSingleton(_api.Object);
    }

    [Test]
    public void Render_GivenAccounts_ShowsTableWithFlags()
    {
        var accountId = Guid.NewGuid();
        SetUpAccounts(
            new AccountAdminSummaryDto(accountId, "ann@example.test", "Ann", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), true, false, 1500, 2),
            new AccountAdminSummaryDto(Guid.NewGuid(), "root@example.test", "Root", DateTimeOffset.UtcNow, false, true, 0, 1));

        var page = Render<AdminUsers>();

        page.WaitForAssertion(() => page.FindAll(".user-row").Count.ShouldBe(2));
        var first = page.FindAll(".user-row")[0];
        first.QuerySelector("a")!.GetAttribute("href").ShouldBe($"admin/users/{accountId}");
        first.TextContent.ShouldContain("1500");
        first.QuerySelector(".user-disabled").ShouldNotBeNull();
        first.QuerySelector(".user-admin").ShouldBeNull();
        page.FindAll(".user-row")[1].QuerySelector(".user-admin").ShouldNotBeNull();
        _api.Verify(api => api.FindAdminAccountsAsync(null, 1, AdminUsers.PageSize, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Search_GivenText_SendsTrimmedSearchFromFirstPage()
    {
        SetUpAccounts();
        var page = Render<AdminUsers>();
        page.WaitForAssertion(() => page.FindAll(".users-empty").Count.ShouldBe(1));

        page.Find("#user-search").Change("  ann ");
        page.Find("form.user-search").Submit();

        _api.Verify(api => api.FindAdminAccountsAsync("ann", 1, AdminUsers.PageSize, It.IsAny<CancellationToken>()), Times.Once);
    }

    private void SetUpAccounts(params AccountAdminSummaryDto[] accounts)
    {
        _api.Setup(api => api.FindAdminAccountsAsync(It.IsAny<string?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResult<PagedResult<AccountAdminSummaryDto>>.Succeeded(new PagedResult<AccountAdminSummaryDto>(accounts, 1, AdminUsers.PageSize, accounts.Length)));
    }
}
