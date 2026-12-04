using AiPoker.Application.Common;
using AiPoker.Contracts;
using AiPoker.Domain;
using AiPoker.Games.Abstractions;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables;

public sealed record FindGameTypesQuery : IQuery;

public sealed class GameTypeList(IReadOnlyList<GameTypeDto> items)
{
    public IReadOnlyList<GameTypeDto> Items { get; } = items;
}

public sealed class FindGameTypesQueryHandler : IQueryHandler<FindGameTypesQuery, GameTypeList>
{
    private readonly IGameEngineRegistry _registry;

    public FindGameTypesQueryHandler(IGameEngineRegistry registry)
    {
        _registry = registry;
    }

    public Task<IQueryResult<GameTypeList>> ExecuteAsync(FindGameTypesQuery query, CancellationToken cancellationToken)
    {
        var items = _registry.FindGameTypes()
            .Select(definition => new GameTypeDto(definition.Id, definition.Name, definition.Category, definition.Description, definition.MinimumPlayers, definition.MaximumPlayers))
            .ToList();
        return Task.FromResult(Results.Found(new GameTypeList(items)));
    }
}

/// <summary>Public, open tables, optionally for one game type. Only lobby-level information.</summary>
public sealed record FindOpenTablesQuery(Guid? GameTypeId) : IQuery;

public sealed class TableSummaryList(IReadOnlyList<TableSummaryDto> items)
{
    public IReadOnlyList<TableSummaryDto> Items { get; } = items;
}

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
                table.Id,
                table.Name,
                table.GameTypeId,
                table.MaximumSeats,
                table.IsPublic,
                table.IsOpen,
                table.SettingsJson,
                SeatsTaken = table.Seats.Count(seat => seat.PersonaId != null),
            })
            .ToListAsync(cancellationToken);

        var items = tables
            .Where(table => _registry.Contains(table.GameTypeId))
            .OrderBy(table => table.Name)
            .Select(table =>
            {
                var engine = _registry.GetEngine(table.GameTypeId);
                return new TableSummaryDto(
                    table.Id,
                    table.Name,
                    table.GameTypeId,
                    engine.Definition.Name,
                    table.MaximumSeats,
                    table.SeatsTaken,
                    table.IsPublic,
                    table.IsOpen,
                    engine.GetSettingsSummary(table.SettingsJson));
            })
            .ToList();

        return Results.Found(new TableSummaryList(items));
    }
}

/// <summary>Full table view for someone who has joined it. The hand is filtered to what this persona may see.</summary>
public sealed record GetTableDetailQuery(ActorContext Actor, Guid TableId) : IQuery;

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
            table.NextHandStartsUtc));
    }
}

public sealed record IsTableMemberQuery(Guid TableId, Guid PersonaId) : IQuery;

public sealed class TableMembership(bool isMember)
{
    public bool IsMember { get; } = isMember;
}

public sealed class IsTableMemberQueryHandler : IQueryHandler<IsTableMemberQuery, TableMembership>
{
    private readonly IAppDbContext _dbContext;

    public IsTableMemberQueryHandler(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IQueryResult<TableMembership>> ExecuteAsync(IsTableMemberQuery query, CancellationToken cancellationToken)
    {
        var isMember = await _dbContext.TableObservers.AnyAsync(
            observer => observer.TableId == query.TableId && observer.PersonaId == query.PersonaId,
            cancellationToken);
        return Results.Found(new TableMembership(isMember));
    }
}

public sealed record FindRankingsQuery(int Count = 100) : IQuery;

public sealed class RankingList(IReadOnlyList<RankingDto> items)
{
    public IReadOnlyList<RankingDto> Items { get; } = items;
}

public sealed class FindRankingsQueryHandler : IQueryHandler<FindRankingsQuery, RankingList>
{
    private readonly IAppDbContext _dbContext;

    public FindRankingsQueryHandler(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IQueryResult<RankingList>> ExecuteAsync(FindRankingsQuery query, CancellationToken cancellationToken)
    {
        var totals = await _dbContext.HandResults
            .AsNoTracking()
            .GroupBy(result => result.PersonaId)
            .Select(group => new { PersonaId = group.Key, NetCredits = group.Sum(result => result.NetCredits), HandsPlayed = group.Count() })
            .ToListAsync(cancellationToken);

        var personaIds = totals.Select(total => total.PersonaId).ToList();
        var personas = await _dbContext.Personas
            .AsNoTracking()
            .Where(persona => personaIds.Contains(persona.Id))
            .ToDictionaryAsync(persona => persona.Id, cancellationToken);

        var items = totals
            .Where(total => personas.ContainsKey(total.PersonaId))
            .OrderByDescending(total => total.NetCredits)
            .ThenByDescending(total => total.HandsPlayed)
            .Take(query.Count)
            .Select((total, index) => new RankingDto(
                index + 1,
                total.PersonaId,
                personas[total.PersonaId].Name,
                personas[total.PersonaId].Type == PersonaType.Ai,
                total.NetCredits,
                total.HandsPlayed))
            .ToList();

        return Results.Found(new RankingList(items));
    }
}

/// <summary>Background work that is due: hands waiting to start and turns whose time has run out.</summary>
public sealed record FindDueTableWorkQuery(DateTimeOffset Now) : IQuery;

public sealed class DueTableWork(IReadOnlyList<Guid> tableIdsReadyToStartHand, IReadOnlyList<Guid> tableIdsWithExpiredTurn)
{
    public IReadOnlyList<Guid> TableIdsReadyToStartHand { get; } = tableIdsReadyToStartHand;

    public IReadOnlyList<Guid> TableIdsWithExpiredTurn { get; } = tableIdsWithExpiredTurn;
}

public sealed class FindDueTableWorkQueryHandler : IQueryHandler<FindDueTableWorkQuery, DueTableWork>
{
    private readonly IAppDbContext _dbContext;

    public FindDueTableWorkQueryHandler(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IQueryResult<DueTableWork>> ExecuteAsync(FindDueTableWorkQuery query, CancellationToken cancellationToken)
    {
        var readyCandidates = await _dbContext.Tables
            .AsNoTracking()
            .Where(table => table.CurrentHandId == null && table.NextHandStartsUtc != null)
            .Select(table => new { table.Id, table.NextHandStartsUtc })
            .ToListAsync(cancellationToken);

        var expiredCandidates = await _dbContext.Hands
            .AsNoTracking()
            .Where(hand => hand.Status == HandStatus.InProgress && hand.ActionDeadlineUtc != null)
            .Select(hand => new { hand.TableId, hand.ActionDeadlineUtc })
            .ToListAsync(cancellationToken);

        return Results.Found(new DueTableWork(
            readyCandidates.Where(table => table.NextHandStartsUtc <= query.Now).Select(table => table.Id).ToList(),
            expiredCandidates.Where(hand => hand.ActionDeadlineUtc <= query.Now).Select(hand => hand.TableId).Distinct().ToList()));
    }
}

internal static class TableMapping
{
    public static SeatDto ToSeatDto(Seat seat)
    {
        return new SeatDto(
            seat.Id,
            seat.SeatNumber,
            seat.IsFree,
            seat.PersonaId,
            seat.Persona?.Name,
            seat.Persona?.Type == PersonaType.Ai,
            seat.Stack,
            seat.Status.ToString());
    }

    public static SeatChangedPayload ToSeatChangedPayload(Seat seat)
    {
        return new SeatChangedPayload(seat.SeatNumber, seat.PersonaId, seat.Persona?.Name, seat.Persona?.Type == PersonaType.Ai, seat.Stack, seat.Status.ToString());
    }
}
