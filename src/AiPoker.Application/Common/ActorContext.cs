using AiPoker.Domain;

namespace AiPoker.Application.Common;

/// <summary>
/// Who is executing a command. Always built by the host from the authenticated token (never from request bodies) and
/// carried on every command so the command log records who did what.
/// </summary>
/// <param name="IsSystemAdmin">System administrators may browse but only run commands marked for them or for their own account.</param>
public sealed record ActorContext(Guid AccountId, Guid PersonaId, ActorType ActorType, bool IsSystemAdmin = false)
{
    public static ActorContext System { get; } = new(Guid.Empty, Guid.Empty, ActorType.System);

    public static ActorContext Anonymous { get; } = new(Guid.Empty, Guid.Empty, ActorType.Human);

    public bool IsSystem => ActorType == ActorType.System;
}
