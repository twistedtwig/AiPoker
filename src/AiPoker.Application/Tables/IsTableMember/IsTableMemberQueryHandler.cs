using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables.IsTableMember;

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
