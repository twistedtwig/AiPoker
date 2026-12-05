using AiPoker.Application.Common;
using AiPoker.Contracts.Admin;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Admin.GetAccountAdminDetail;

public sealed class GetAccountAdminDetailQueryHandler : IQueryHandler<GetAccountAdminDetailQuery, AccountAdminDetailDto>
{
    private const int RecentTransactionCount = 25;

    private readonly IAppDbContext _dbContext;
    private readonly IIdentityService _identityService;

    public GetAccountAdminDetailQueryHandler(IAppDbContext dbContext, IIdentityService identityService)
    {
        _dbContext = dbContext;
        _identityService = identityService;
    }

    public async Task<IQueryResult<AccountAdminDetailDto>> ExecuteAsync(GetAccountAdminDetailQuery query, CancellationToken cancellationToken)
    {
        if (!query.Actor.IsSystemAdmin)
        {
            return Results.QueryFailure<AccountAdminDetailDto>(FailureKind.Forbidden, "Only system administrators can view accounts.");
        }

        var account = await _dbContext.Accounts
            .AsNoTracking()
            .Include(existing => existing.Personas)
            .SingleOrDefaultAsync(existing => existing.Id == query.AccountId, cancellationToken);
        if (account is null)
        {
            return Results.QueryFailure<AccountAdminDetailDto>(FailureKind.NotFound, "Account not found.");
        }

        var users = await _identityService.FindUsersAsync([account.Id], cancellationToken);
        var user = users.GetValueOrDefault(account.Id);
        var seats = await _dbContext.Seats
            .AsNoTracking()
            .Where(seat => seat.AccountId == account.Id)
            .Join(_dbContext.Tables, seat => seat.TableId, table => table.Id, (seat, table) => new { Seat = seat, TableName = table.Name })
            .ToListAsync(cancellationToken);
        var transactions = await _dbContext.CreditTransactions
            .AsNoTracking()
            .Where(transaction => transaction.AccountId == account.Id)
            .OrderByDescending(transaction => transaction.CreatedUtc)
            .Take(RecentTransactionCount)
            .ToListAsync(cancellationToken);

        return Results.Found(new AccountAdminDetailDto(
            account.Id,
            user?.Email ?? string.Empty,
            account.DisplayName,
            account.CreatedUtc,
            account.IsDisabled,
            account.DisabledUtc,
            user?.IsSystemAdmin ?? false,
            account.CurrentCredits,
            account.TotalCreditsObtained,
            account.Personas
                .OrderBy(persona => persona.Type)
                .ThenBy(persona => persona.Name)
                .Select(persona => new PersonaAdminDto(persona.Id, persona.Name, persona.Type.ToString(), persona.IsActive, persona.Level, persona.CurrentXp, persona.AllTimeXp, persona.CreatedUtc))
                .ToList(),
            seats
                .Select(entry => new SeatAdminDto(entry.Seat.TableId, entry.TableName, entry.Seat.SeatNumber, entry.Seat.PersonaId ?? Guid.Empty, entry.Seat.Stack, entry.Seat.Status.ToString()))
                .ToList(),
            transactions
                .Select(transaction => new CreditTransactionDto(transaction.Id, transaction.Type.ToString(), transaction.Amount, transaction.BalanceAfter, transaction.TableId, transaction.CreatedUtc))
                .ToList()));
    }
}
