using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Query;

namespace AiPoker.Application.Tables.FindOpenTables;

/// <summary>Public, open tables, optionally for one game type. Only lobby-level information.</summary>
/// <param name="Actor">When given, each table says whether this persona meets its requirements.</param>
public sealed record FindOpenTablesQuery(Guid? GameTypeId, ActorContext? Actor = null) : IQuery;
