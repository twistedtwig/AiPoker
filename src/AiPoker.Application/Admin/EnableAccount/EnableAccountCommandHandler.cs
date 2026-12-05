using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Admin.EnableAccount;

public sealed class EnableAccountCommandHandler : ICommandHandler<EnableAccountCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly IIdentityService _identityService;

    public EnableAccountCommandHandler(IAppDbContext dbContext, IIdentityService identityService)
    {
        _dbContext = dbContext;
        _identityService = identityService;
    }

    public async Task<ICommandResult> ExecuteAsync(EnableAccountCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystemAdmin)
        {
            return Results.Failure(FailureKind.Forbidden, "Only system administrators can enable accounts.");
        }

        var account = await _dbContext.Accounts.SingleOrDefaultAsync(existing => existing.Id == command.AccountId, cancellationToken);
        if (account is null)
        {
            return Results.Failure(FailureKind.NotFound, "Account not found.");
        }

        account.IsDisabled = false;
        account.DisabledUtc = null;
        await _dbContext.SaveChangesAsync(cancellationToken);
        await _identityService.SetLockedOutAsync(account.Id, false, cancellationToken);
        return Results.Success();
    }
}
