using AiPoker.Application.Common;
using AiPoker.Contracts;
using AiPoker.Domain;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables;

/// <summary>System command run at start-up: creates an area (the Public area for now) if it does not exist.</summary>
public sealed record EnsureAreaCommand(ActorContext Actor, Guid AreaId, AreaType Type, string Name, bool EarnsXp) : ICommand;

public sealed class EnsureAreaCommandHandler : ICommandHandler<EnsureAreaCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public EnsureAreaCommandHandler(IAppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(EnsureAreaCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Only the system can create areas at the moment.");
        }

        if (!await _dbContext.Areas.AnyAsync(area => area.Id == command.AreaId, cancellationToken))
        {
            _dbContext.Areas.Add(new Area
            {
                Id = command.AreaId,
                Type = command.Type,
                Name = command.Name,
                EarnsXp = command.EarnsXp,
                IsActive = true,
                CreatedUtc = _timeProvider.GetUtcNow(),
            });
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new CommandResultWithGuidId(true, command.AreaId);
    }
}

public sealed record FindAreasQuery : IQuery;

public sealed class AreaList(IReadOnlyList<AreaDto> items)
{
    public IReadOnlyList<AreaDto> Items { get; } = items;
}

public sealed class FindAreasQueryHandler : IQueryHandler<FindAreasQuery, AreaList>
{
    private readonly IAppDbContext _dbContext;

    public FindAreasQueryHandler(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IQueryResult<AreaList>> ExecuteAsync(FindAreasQuery query, CancellationToken cancellationToken)
    {
        var areas = await _dbContext.Areas
            .AsNoTracking()
            .Where(area => area.IsActive)
            .OrderBy(area => area.Name)
            .ToListAsync(cancellationToken);
        return Results.Found(new AreaList(areas.Select(area => new AreaDto(area.Id, area.Name, area.Type.ToString(), area.EarnsXp)).ToList()));
    }
}
