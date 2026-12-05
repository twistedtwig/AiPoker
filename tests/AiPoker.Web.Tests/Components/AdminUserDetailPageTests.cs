using AiPoker.Contracts.Admin;
using AiPoker.Web.Api;
using AiPoker.Web.Components.Pages.Admin;
using Microsoft.Extensions.DependencyInjection;

namespace AiPoker.Web.Tests.Components;

public class AdminUserDetailPageTests : ComponentTestBase
{
    private static readonly Guid AccountId = Guid.Parse("8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0401");
    private static readonly Guid PersonaId = Guid.Parse("8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0402");
    private static readonly Guid TableId = Guid.Parse("8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0403");

    private Mock<IAiPokerApiClient> _api = null!;

    [SetUp]
    public void SetUp()
    {
        _api = new Mock<IAiPokerApiClient>();
        Context.Services.AddSingleton(_api.Object);
    }

    [Test]
    public void Render_GivenAccount_ShowsPersonasSeatsAndTransactions()
    {
        SetUpAccount(Detail(isDisabled: false));

        var page = RenderPage();

        page.WaitForAssertion(() => page.Find(".user-email").TextContent.ShouldBe("ann@example.test"));
        var persona = page.Find(".admin-persona-row");
        persona.TextContent.ShouldContain("Ann");
        persona.TextContent.ShouldContain("320.5");
        page.Find(".admin-seat-row").TextContent.ShouldContain("Main table");
        var transaction = page.Find(".admin-transaction-row");
        transaction.TextContent.ShouldContain("BuyIn");
        transaction.TextContent.ShouldContain("Main table");
        page.FindAll(".disable-account").Count.ShouldBe(1);
    }

    [Test]
    public void ClickDisable_GivenNoConfirmation_DoesNotCallApi()
    {
        SetUpAccount(Detail(isDisabled: false));
        var page = RenderPage();
        page.WaitForAssertion(() => page.FindAll(".disable-account").Count.ShouldBe(1));

        page.Find(".disable-account").Click();

        page.Find(".confirm-toggle").TextContent.ShouldContain("Disable ann@example.test?");
        _api.Verify(api => api.DisableAccountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);

        page.Find(".cancel-toggle").Click();

        page.FindAll(".confirm-toggle").ShouldBeEmpty();
    }

    [Test]
    public void ConfirmDisable_GivenActiveAccount_DisablesAndReloads()
    {
        SetUpAccount(Detail(isDisabled: false));
        _api.Setup(api => api.DisableAccountAsync(AccountId, It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult.Succeeded());
        var page = RenderPage();
        page.WaitForAssertion(() => page.FindAll(".disable-account").Count.ShouldBe(1));
        SetUpAccount(Detail(isDisabled: true));

        page.Find(".disable-account").Click();
        page.Find(".confirm-disable").Click();

        _api.Verify(api => api.DisableAccountAsync(AccountId, It.IsAny<CancellationToken>()), Times.Once);
        page.WaitForAssertion(() => page.FindAll(".enable-account").Count.ShouldBe(1));
        page.FindAll(".user-disabled").Count.ShouldBe(1);
    }

    [Test]
    public void ConfirmEnable_GivenDisabledAccount_EnablesIt()
    {
        SetUpAccount(Detail(isDisabled: true));
        _api.Setup(api => api.EnableAccountAsync(AccountId, It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult.Succeeded());
        var page = RenderPage();
        page.WaitForAssertion(() => page.FindAll(".enable-account").Count.ShouldBe(1));

        page.Find(".enable-account").Click();
        page.Find(".confirm-enable").Click();

        _api.Verify(api => api.EnableAccountAsync(AccountId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void SetAccountId_GivenNextAccountFailsToLoad_HidesThePreviousAccountAndItsActions()
    {
        var otherAccountId = Guid.NewGuid();
        SetUpAccount(Detail(isDisabled: false));
        _api.Setup(api => api.GetAdminAccountAsync(otherAccountId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResult<AccountAdminDetailDto>.Failed(System.Net.HttpStatusCode.ServiceUnavailable, ApiResult.CreateValidation("Try again later.")));
        var page = RenderPage();
        page.WaitForAssertion(() => page.FindAll(".disable-account").Count.ShouldBe(1));

        page.Render(parameters => parameters.Add(component => component.AccountId, otherAccountId));

        page.WaitForAssertion(() => page.FindAll(".user-email").ShouldBeEmpty());
        page.FindAll(".disable-account").ShouldBeEmpty();
        _api.Verify(api => api.DisableAccountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Render_GivenEmptyAccount_ShowsEmptyStates()
    {
        SetUpAccount(Detail(isDisabled: false) with { Personas = [], Seats = [], RecentTransactions = [] });

        var page = RenderPage();

        page.WaitForAssertion(() => page.FindAll(".personas-empty").Count.ShouldBe(1));
        page.FindAll(".seats-empty").Count.ShouldBe(1);
        page.FindAll(".transactions-empty").Count.ShouldBe(1);
    }

    private static AccountAdminDetailDto Detail(bool isDisabled)
    {
        var now = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        return new AccountAdminDetailDto(
            AccountId,
            "ann@example.test",
            "Ann",
            now,
            isDisabled,
            isDisabled ? now : null,
            false,
            1500,
            2000,
            [new PersonaAdminDto(PersonaId, "Ann", "Human", true, 3, 320.5m, 400m, now)],
            [new SeatAdminDto(TableId, "Main table", 2, PersonaId, 180, "Playing")],
            [new CreditTransactionDto(Guid.NewGuid(), "BuyIn", -200, 1500, TableId, now)]);
    }

    private void SetUpAccount(AccountAdminDetailDto detail)
    {
        _api.Setup(api => api.GetAdminAccountAsync(AccountId, It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult<AccountAdminDetailDto>.Succeeded(detail));
    }

    private IRenderedComponent<AdminUserDetail> RenderPage()
    {
        return Render<AdminUserDetail>(parameters => parameters.Add(page => page.AccountId, AccountId));
    }
}
