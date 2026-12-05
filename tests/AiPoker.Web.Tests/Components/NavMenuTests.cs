using AiPoker.Web.Authentication;
using AiPoker.Web.Components.Layout;

namespace AiPoker.Web.Tests.Components;

public class NavMenuTests : ComponentTestBase
{
    [Test]
    public void Render_GivenSystemAdmin_ShowsAdminLink()
    {
        SignInAs("Root", SystemRoles.SystemAdmin);

        var menu = Render<NavMenu>();

        menu.Find(".admin-link").GetAttribute("href").ShouldBe("admin");
    }

    [Test]
    public void Render_GivenNormalUser_HidesAdminLinkButShowsFaq()
    {
        SignInAs("Ann");

        var menu = Render<NavMenu>();

        menu.FindAll(".admin-link").ShouldBeEmpty();
        menu.FindAll("a[href='faq']").Count.ShouldBe(1);
    }

    [Test]
    public void Render_GivenAnonymousVisitor_HidesAdminLink()
    {
        SignOut();

        var menu = Render<NavMenu>();

        menu.FindAll(".admin-link").ShouldBeEmpty();
    }
}
