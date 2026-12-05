using AiPoker.Web.Components.Pages;

namespace AiPoker.Web.Tests.Components;

public class FaqPageTests : ComponentTestBase
{
    [TestCase("100 XP")]
    [TestCase("more than 20 hands")]
    [TestCase("10% of the XP")]
    [TestCase("50% more XP")]
    [TestCase("all-time XP")]
    [TestCase("Chasing the river")]
    [TestCase("5–30 minutes")]
    public void Render_GivenPage_ExplainsXpLevelsAndStatistics(string expected)
    {
        var page = Render<Faq>();

        page.Markup.ShouldContain(expected);
    }
}
