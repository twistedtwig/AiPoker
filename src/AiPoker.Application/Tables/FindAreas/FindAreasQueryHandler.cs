using AiPoker.Application.Common;
using AiPoker.Contracts.Progression;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables.FindAreas;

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
