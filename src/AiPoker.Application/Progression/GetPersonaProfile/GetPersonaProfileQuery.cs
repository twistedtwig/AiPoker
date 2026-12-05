using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Query;

namespace AiPoker.Application.Progression.GetPersonaProfile;

/// <summary>
/// A persona's profile. Everyone signed in sees the name, level, badges and headline results; XP, progress to the next
/// level and detailed Texas Hold'em statistics are only shown to the persona's own account.
/// </summary>
public sealed record GetPersonaProfileQuery(ActorContext Actor, Guid PersonaId) : IQuery;
