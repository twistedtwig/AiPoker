using AiPoker.Application.Common;
using AiPoker.Contracts.Tables;
using AiPoker.Games.Abstractions;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables.GetTableDetail;

public sealed class GetTableDetailQueryHandler : IQueryHandler<GetTableDetailQuery, TableDetailDto>
{
    private readonly IAppDbContext _dbContext;
    private readonly IGameEngineRegistry _registry;

    public GetTableDetailQueryHandler(IAppDbContext dbContext, IGameEngineRegistry registry)
    {
        _dbContext = dbContext;
        _registry = registry;
    }

    public async Task<IQueryResult<TableDetailDto>> ExecuteAsync(GetTableDetailQuery query, CancellationToken cancellationToken)
    {
        var table = await _dbContext.Tables
            .AsNoTracking()
            .Include(existing => existing.Seats)
            .ThenInclude(seat => seat.Persona)
            .SingleOrDefaultAsync(existing => existing.Id == query.TableId, cancellationToken);
        if (table is null)
        {
            return Results.QueryFailure<TableDetailDto>(FailureKind.NotFound, "Table not found.");
        }

        var isMember = await _dbContext.TableObservers.AnyAsync(
            observer => observer.TableId == table.Id && observer.PersonaId == query.Actor.PersonaId,
            cancellationToken);
        if (!isMember)
        {
            return Results.QueryFailure<TableDetailDto>(FailureKind.Forbidden, "Join the table to see it.");
        }

        var engine = _registry.GetEngine(table.GameTypeId);
        var mySeatNumber = table.Seats.FirstOrDefault(seat => seat.PersonaId == query.Actor.PersonaId)?.SeatNumber;

        object? handView = null;
        DateTimeOffset? deadline = null;
        if (table.CurrentHandId is not null)
        {
            var hand = await _dbContext.Hands.AsNoTracking().SingleAsync(existing => existing.Id == table.CurrentHandId, cancellationToken);
            handView = engine.GetView(hand.StateJson, mySeatNumber);
            deadline = hand.ActionDeadlineUtc;
        }

        var seats = table.Seats
            .OrderBy(seat => seat.SeatNumber)
            .Select(TableMapping.ToSeatDto)
            .ToList();

        return Results.Found(new TableDetailDto(
            table.Id,
            table.Name,
            table.GameTypeId,
            engine.Definition.Name,
            table.MinimumPlayers,
            table.MaximumSeats,
            table.IsPublic,
            table.IsOpen,
            engine.GetSettingsSummary(table.SettingsJson),
            seats,
            mySeatNumber,
            handView,
            deadline,
            table.NextHandStartsUtc,
            TableMapping.ToRequirementsDto(table)));
    }
}
