using AiPoker.Application.Common;
using AiPoker.Domain;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables.FindDueTableWork;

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
