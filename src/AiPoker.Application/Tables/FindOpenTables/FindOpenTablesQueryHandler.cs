using AiPoker.Application.Common;
using AiPoker.Contracts.Tables;
using AiPoker.Domain;
using AiPoker.Games.Abstractions;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables.FindOpenTables;

public sealed class FindOpenTablesQueryHandler : IQueryHandler<FindOpenTablesQuery, TableSummaryList>
{
    private readonly IAppDbContext _dbContext;
    private readonly IGameEngineRegistry _registry;

    public FindOpenTablesQueryHandler(IAppDbContext dbContext, IGameEngineRegistry registry)
    {
        _dbContext = dbContext;
        _registry = registry;
    }

    public async Task<IQueryResult<TableSummaryList>> ExecuteAsync(FindOpenTablesQuery query, CancellationToken cancellationToken)
    {
        var tables = await _dbContext.Tables
            .AsNoTracking()
            .Where(table => table.IsOpen && table.IsPublic)
            .Where(table => query.GameTypeId == null || table.GameTypeId == query.GameTypeId)
            .Select(table => new
            {
                Table = table,
                SeatsTaken = table.Seats.Count(seat => seat.PersonaId != null),
            })
            .ToListAsync(cancellationToken);
        var areaNames = await _dbContext.Areas.AsNoTracking().ToDictionaryAsync(area => area.Id, area => area.Name, cancellationToken);

        Persona? persona = null;
        var accountCredits = 0L;
        if (query.Actor is not null && !query.Actor.IsSystem)
        {
            persona = await _dbContext.Personas.AsNoTracking().SingleOrDefaultAsync(existing => existing.Id == query.Actor.PersonaId, cancellationToken);
            accountCredits = await _dbContext.Accounts
                .Where(account => account.Id == query.Actor.AccountId)
                .Select(account => account.CurrentCredits)
                .SingleOrDefaultAsync(cancellationToken);
        }

        var items = tables
            .Where(entry => _registry.Contains(entry.Table.GameTypeId))
            .OrderBy(entry => entry.Table.Name)
            .Select(entry =>
            {
                var table = entry.Table;
                var engine = _registry.GetEngine(table.GameTypeId);
                var reason = query.Actor?.IsSystemAdmin == true
                    ? "System administrators cannot play."
                    : persona is null ? null : TableRequirements.GetReasonCannotSit(table, persona, accountCredits);
                return new TableSummaryDto(
                    table.Id,
                    table.Name,
                    table.GameTypeId,
                    engine.Definition.Name,
                    table.MaximumSeats,
                    entry.SeatsTaken,
                    table.IsPublic,
                    table.IsOpen,
                    engine.GetSettingsSummary(table.SettingsJson),
                    table.AreaId,
                    areaNames.GetValueOrDefault(table.AreaId, string.Empty),
                    TableMapping.ToRequirementsDto(table),
                    reason is null,
                    reason);
            })
            .ToList();

        return Results.Found(new TableSummaryList(items));
    }
}
