using AiPoker.Contracts.Accounts;
using AiPoker.Web.Api;
using AiPoker.Web.Components.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace AiPoker.Web.Tests.Components;

public class RegisterPageTests : ComponentTestBase
{
    private Mock<IAiPokerApiClient> _api = null!;

    [SetUp]
    public void SetUp()
    {
        _api = new Mock<IAiPokerApiClient>();
        Context.Services.AddSingleton(_api.Object);
        SignOut();
    }

    [Test]
    public void Render_GivenAnonymousVisitor_ShowsPasswordRulesHint()
    {
        var page = Render<Register>();

        page.Find(".password-hint").TextContent.ShouldContain("At least 8 characters");
    }

    [TestCase("abcdefgh", "upper case letter")]
    [TestCase("ABCDEFG1", "lower case letter")]
    [TestCase("Abc1", "at least 8 characters")]
    public void Submit_GivenWeakPassword_ShowsRuleAndDoesNotCallApi(string password, string expected)
    {
        var page = Render<Register>();

        Fill(page, password);

        page.WaitForAssertion(() => page.Markup.ShouldContain(expected));
        _api.Verify(api => api.RegisterAsync(It.IsAny<RegisterAccountRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public void Submit_GivenValidPassword_RegistersAccount()
    {
        _api.Setup(api => api.RegisterAsync(It.IsAny<RegisterAccountRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(ApiResult.Succeeded());
        var page = Render<Register>();

        Fill(page, "Sup3rSecret");

        _api.Verify(api => api.RegisterAsync(new RegisterAccountRequest("ann@example.test", "Ann", "Sup3rSecret"), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static void Fill(IRenderedComponent<Register> page, string password)
    {
        page.Find("#email").Change("ann@example.test");
        page.Find("#display-name").Change("Ann");
        page.Find("#password").Change(password);
        page.Find("#confirm-password").Change(password);
        page.Find("form").Submit();
    }
}
