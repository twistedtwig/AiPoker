using System.Collections.Concurrent;
using System.Reflection;

namespace AiPoker.Application.Common;

/// <summary>
/// System administrators can look at everything but must not play or change anything outside the admin area. Any
/// command carrying an administrator's <see cref="ActorContext"/> is refused unless it is marked
/// <see cref="ISystemAdminCommand"/> or <see cref="IOwnAccountCommand"/>.
/// </summary>
public static class SystemAdminCommandPolicy
{
    public const string RejectionMessage = "System administrators cannot do this. Use a normal account to play.";

    private static readonly ConcurrentDictionary<Type, PropertyInfo?> ActorProperties = new();

    public static bool IsAllowed(object command)
    {
        if (command is ISystemAdminCommand or IOwnAccountCommand)
        {
            return true;
        }

        var actor = FindActor(command);
        return actor is null || !actor.IsSystemAdmin;
    }

    public static ActorContext? FindActor(object command)
    {
        var property = ActorProperties.GetOrAdd(
            command.GetType(),
            type => type.GetProperties().FirstOrDefault(candidate => candidate.PropertyType == typeof(ActorContext)));
        return property?.GetValue(command) as ActorContext;
    }
}
