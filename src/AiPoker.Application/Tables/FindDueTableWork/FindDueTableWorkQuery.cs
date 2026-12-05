using HoH.Architecture.CQRS.Query;

namespace AiPoker.Application.Tables.FindDueTableWork;

/// <summary>Background work that is due: hands waiting to start and turns whose time has run out.</summary>
public sealed record FindDueTableWorkQuery(DateTimeOffset Now) : IQuery;
