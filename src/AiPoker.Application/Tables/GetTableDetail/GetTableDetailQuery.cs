using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Query;

namespace AiPoker.Application.Tables.GetTableDetail;

/// <summary>Full table view for someone who has joined it. The hand is filtered to what this persona may see.</summary>
public sealed record GetTableDetailQuery(ActorContext Actor, Guid TableId) : IQuery;
