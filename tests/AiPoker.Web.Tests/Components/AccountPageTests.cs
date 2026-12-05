using System.Net;
using AiPoker.Contracts;
using AiPoker.Contracts.Accounts;
using AiPoker.Web.Api;
using AiPoker.Web.Authentication;
using AiPoker.Web.Components.Pages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AiPoker.Web.Tests.Components;

public class AccountPageTests : ComponentTestBase
{
    private static readonly Guid HumanPersonaId = Guid.Parse("8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0201");
    private static readonly Guid BotPersonaId = Guid.Parse("8c5a3e7e-4b5f-4f0e-9d61-2a1f4f3c0202");

    private Mock<IAiPokerApiClient> _api = null!;

    [SetUp]
    public void SetUp()
    {
        _api = new Mock<IAiPokerApiClient>();
        Context.Services.AddSingleton(_api.Object);
        Context.Services.AddSingleton(Options.Create(new AiPokerApiOptions { BaseUrl = "https://api.test" }));
        var account = new AccountDto(Guid.NewGuid(), "ann@example.test", "Ann", 1500, 2000,
        [
            new PersonaDto(HumanPersonaId, "Ann", "Human", true, DateTimeOffset.UtcNow, 4),
            new PersonaDto(BotPersonaId, "AnnBot", "Ai", true, DateTimeOffset.UtcNow, 2),
        ]);
        _api.Setup(api => api.GetAccountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult<AccountDto>.Succeeded(account));
    }

    [Test]
    public void Render_GivenPersonas_ShowsLevelsAndProfileLinks()
    {
        SignInAs("Ann");

        var page = Render<Account>();

        page.WaitForAssertion(() => page.FindAll(".persona-row").Count.ShouldBe(2));
        page.FindAll(".persona-level").Select(cell => cell.TextContent).ShouldBe(["4", "2"]);
        page.FindAll(".persona-row .persona-link").Select(link => link.GetAttribute("href"))
            .ShouldBe([$"personas/{HumanPersonaId}", $"personas/{BotPersonaId}"]);
        page.FindAll(".create-persona-form").Count.ShouldBe(1);
        page.FindAll(".admin-play-note").ShouldBeEmpty();
    }

    [Test]
    public void Render_GivenSystemAdmin_HidesPersonaCommandsButKeepsPasswordChange()
    {
        SignInAs("Root", SystemRoles.SystemAdmin);

        var page = Render<Account>();

        page.WaitForAssertion(() => page.FindAll(".persona-row").Count.ShouldBe(2));
        page.FindAll(".create-persona-form").ShouldBeEmpty();
        page.FindAll(".persona-row button").ShouldBeEmpty();
        page.Find(".admin-play-note").TextContent.ShouldContain("cannot play");
        page.FindAll("#new-password").Count.ShouldBe(1);
    }

    [Test]
    public void Render_GivenPage_ShowsPasswordRulesHint()
    {
        var page = Render<Account>();

        page.WaitForAssertion(() => page.Find(".password-hint").TextContent.ShouldContain("upper case letter"));
    }

    [TestCase("short1A", "at least 8 characters")]
    [TestCase("alllower1", "upper case letter")]
    [TestCase("NoDigitsHere", "digit")]
    public void SubmitPassword_GivenWeakPassword_ShowsRuleAndDoesNotCallApi(string newPassword, string expected)
    {
        var page = Render<Account>();
        page.WaitForAssertion(() => page.FindAll("#new-password").Count.ShouldBe(1));

        FillPassword(page, "Old-passw0rd", newPassword);

        page.WaitForAssertion(() => page.Markup.ShouldContain(expected));
        _api.Verify(api => api.ChangePasswordAsync(It.IsAny<ChangePasswordRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void SubmitPassword_GivenValidPassword_CallsApiAndConfirms()
    {
        _api.Setup(api => api.ChangePasswordAsync(It.IsAny<ChangePasswordRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult.Succeeded());
        var page = Render<Account>();
        page.WaitForAssertion(() => page.FindAll("#new-password").Count.ShouldBe(1));

        FillPassword(page, "Old-passw0rd", "New-passw0rd");

        page.WaitForAssertion(() => page.Markup.ShouldContain("Your password has been changed."));
        _api.Verify(api => api.ChangePasswordAsync(new ChangePasswordRequest("Old-passw0rd", "New-passw0rd"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void SubmitPassword_GivenApiRejects_ShowsApiError()
    {
        var validation = new ValidationResponse(false, new Dictionary<string, List<string>> { ["CurrentPassword"] = ["The current password is wrong."] });
        _api.Setup(api => api.ChangePasswordAsync(It.IsAny<ChangePasswordRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiResult.Failed(HttpStatusCode.BadRequest, validation));
        var page = Render<Account>();
        page.WaitForAssertion(() => page.FindAll("#new-password").Count.ShouldBe(1));

        FillPassword(page, "Wrong-passw0rd", "New-passw0rd");

        page.WaitForAssertion(() => page.Find(".api-errors").TextContent.ShouldContain("The current password is wrong."));
    }

    private static void FillPassword(IRenderedComponent<Account> page, string currentPassword, string newPassword)
    {
        page.Find("#current-password").Change(currentPassword);
        page.Find("#new-password").Change(newPassword);
        page.Find("#confirm-new-password").Change(newPassword);
        page.Find("#new-password").Closest("form")!.Submit();
    }
}
