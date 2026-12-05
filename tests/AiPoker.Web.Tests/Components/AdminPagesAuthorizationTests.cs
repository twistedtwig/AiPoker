using System.Security.Claims;
using System.Reflection;
using AiPoker.Web.Authentication;
using AiPoker.Web.Components.Pages;
using AiPoker.Web.Components.Pages.Admin;
using Microsoft.AspNetCore.Authorization;

namespace AiPoker.Web.Tests.Components;

public class AdminPagesAuthorizationTests
{
    [TestCase(typeof(AdminHome))]
    [TestCase(typeof(AdminJobs))]
    [TestCase(typeof(AdminUsers))]
    [TestCase(typeof(AdminUserDetail))]
    public void AuthorizeAttribute_GivenAdminPage_RequiresSystemAdminRole(Type pageType)
    {
        var attribute = pageType.GetCustomAttribute<AuthorizeAttribute>();

        attribute.ShouldNotBeNull();
        attribute.Roles.ShouldBe(SystemRoles.SystemAdmin);
    }

    [TestCase(typeof(PersonaProfile))]
    [TestCase(typeof(Account))]
    public void AuthorizeAttribute_GivenSignedInPage_HasNoRoleRestriction(Type pageType)
    {
        var attribute = pageType.GetCustomAttribute<AuthorizeAttribute>();

        attribute.ShouldNotBeNull();
        attribute.Roles.ShouldBeNull();
    }

    [Test]
    public void IsSystemAdmin_GivenRoleClaimTypeRole_ReturnsTrue()
    {
        var identity = new ClaimsIdentity(
            [new Claim(WebClaimTypes.Role, SystemRoles.SystemAdmin)],
            "Cookies",
            WebClaimTypes.Name,
            WebClaimTypes.Role);

        new ClaimsPrincipal(identity).IsSystemAdmin().ShouldBeTrue();
    }

    [Test]
    public void IsSystemAdmin_GivenAnonymousUser_ReturnsFalse()
    {
        new ClaimsPrincipal(new ClaimsIdentity()).IsSystemAdmin().ShouldBeFalse();
    }
}
