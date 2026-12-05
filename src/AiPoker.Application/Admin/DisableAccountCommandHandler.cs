namespace AiPoker.Application.Admin;

using Common;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;
using Tables;

public sealed class DisableAccountCommandHandler : ICommandHandler<DisableAccountCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly IIdentityService _identityService;
    private readonly ITokenRevocationService _tokenRevocationService;
    private readonly TableWorkflow _workflow;
    private readonly ITableLockProvider _lockProvider;

    public DisableAccountCommandHandler(
        IAppDbContext dbContext,
        IIdentityService identityService,
        ITokenRevocationService tokenRevocationService,
        TableWorkflow workflow,
        ITableLockProvider lockProvider)
    {
        _dbContext = dbContext;
        _identityService = identityService;
        _tokenRevocationService = tokenRevocationService;
        _workflow = workflow;
        _lockProvider = lockProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(DisableAccountCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystemAdmin)
        {
            return Results.Failure(FailureKind.Forbidden, "Only system administrators can disable accounts.");
        }

        if (command.AccountId == command.Actor.AccountId)
        {
            return Results.Failure(FailureKind.Conflict, "You cannot disable your own account.");
        }

        var account = await _dbContext.Accounts.SingleOrDefaultAsync(existing => existing.Id == command.AccountId, cancellationToken);
        if (account is null)
        {
            return Results.Failure(FailureKind.NotFound, "Account not found.");
        }

        if (!account.IsDisabled)
        {
            account.IsDisabled = true;
            account.DisabledUtc = _workflow.Now;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await _identityService.SetLockedOutAsync(account.Id, true, cancellationToken);
        await _tokenRevocationService.RevokeForAccountAsync(account.Id, cancellationToken);

        var tableIds = await _dbContext.Seats
            .Where(seat => seat.AccountId == account.Id)
            .Select(seat => seat.TableId)
            .Distinct()
            .ToListAsync(cancellationToken);
        foreach (var tableId in tableIds)
        {
            using var tableLock = await _lockProvider.AcquireAsync(tableId, cancellationToken);
            var table = await _workflow.FindTableAsync(tableId, cancellationToken);
            var seat = table?.Seats.SingleOrDefault(existing => existing.AccountId == account.Id);
            if (table is null || seat is null)
            {
                continue;
            }

            await StandUpCommandHandler.StandUpAsync(_workflow, table, seat, cancellationToken);
            await _workflow.SaveAndNotifyAsync(cancellationToken);
        }

        return Results.Success();
    }
}
