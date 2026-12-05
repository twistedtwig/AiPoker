using HoH.Architecture.CQRS.Query;

namespace AiPoker.Application.Tables.IsTableMember;

public sealed record IsTableMemberQuery(Guid TableId, Guid PersonaId) : IQuery;
