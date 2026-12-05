using System.Reflection;
using AiPoker.Application.Accounts;
using AiPoker.Application.Admin;
using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using AiPoker.Application.Tables;
using AiPoker.Domain;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Tests.Common;

public class SystemAdminCommandPolicyTests
{
    private static readonly ActorContext Admin = new(Guid.NewGuid(), Guid.NewGuid(), ActorType.Human, IsSystemAdmin: true);
    private static readonly ActorContext Player = new(Guid.NewGuid(), Guid.NewGuid(), ActorType.Human);

    private static readonly Type[] CommandsAdminsMayRun =
    [
        typeof(ChangePasswordCommand),
        typeof(DisableAccountCommand),
        typeof(EnableAccountCommand),
        typeof(RevokeAccountTokensCommand),
        typeof(RevokePersonaTokensCommand),
        typeof(RetryBackgroundJobCommand),
        typeof(CancelBackgroundJobCommand),
    ];

    [Test]
    public void IsAllowed_GivenAdminAndPlayCommand_Refuses()
    {
        SystemAdminCommandPolicy.IsAllowed(new TakeSeatCommand(Admin, Guid.NewGuid(), 1)).ShouldBeFalse();
        SystemAdminCommandPolicy.IsAllowed(new JoinTableCommand(Admin, Guid.NewGuid())).ShouldBeFalse();
    }

    [Test]
    public void IsAllowed_GivenPlayerAndPlayCommand_Allows()
    {
        SystemAdminCommandPolicy.IsAllowed(new TakeSeatCommand(Player, Guid.NewGuid(), 1)).ShouldBeTrue();
    }

    [Test]
    public void IsAllowed_GivenAdminAndOwnPasswordChange_Allows()
    {
        SystemAdminCommandPolicy.IsAllowed(new ChangePasswordCommand(Admin, "Old-pass1", "New-pass1")).ShouldBeTrue();
    }

    [Test]
    public void CommandTypes_GivenEveryCommandWithAnActor_OnlyTheExpectedOnesAreOpenToAdmins()
    {
        var commandTypes = typeof(ActorContext).Assembly.GetTypes()
            .Where(type => typeof(ICommand).IsAssignableFrom(type) && !type.IsAbstract)
            .Where(type => type.GetProperties().Any(property => property.PropertyType == typeof(ActorContext)))
            .ToList();

        var openToAdmins = commandTypes
            .Where(type => typeof(ISystemAdminCommand).IsAssignableFrom(type) || typeof(IOwnAccountCommand).IsAssignableFrom(type))
            .ToList();

        openToAdmins.ShouldBe(CommandsAdminsMayRun, ignoreOrder: true);
        commandTypes.Count.ShouldBeGreaterThan(openToAdmins.Count + 10);
    }

    [Test]
    public void FindActor_GivenCommandWithoutActor_ReturnsNull()
    {
        var command = new RegisterAccountCommand(Guid.NewGuid(), "someone@example.com", "Someone", "Passw0rd");

        SystemAdminCommandPolicy.FindActor(command).ShouldBeNull();
        SystemAdminCommandPolicy.IsAllowed(command).ShouldBeTrue();
        typeof(RegisterAccountCommand).GetProperties(BindingFlags.Public | BindingFlags.Instance).ShouldNotContain(property => property.PropertyType == typeof(ActorContext));
    }
}
