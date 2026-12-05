using AiPoker.Application.Common;
using AiPoker.Contracts.Realtime;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables.BuyIn;

public sealed class BuyInCommandHandler : ICommandHandler<BuyInCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TableWorkflow _workflow;
    private readonly ITableLockProvider _lockProvider;

    public BuyInCommandHandler(IAppDbContext dbContext, TableWorkflow workflow, ITableLockProvider lockProvider)
    {
        _dbContext = dbContext;
        _workflow = workflow;
        _lockProvider = lockProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(BuyInCommand command, CancellationToken cancellationToken)
    {
        using var tableLock = await _lockProvider.AcquireAsync(command.TableId, cancellationToken);

        var table = await _workflow.GetTableAsync(command.TableId, cancellationToken);
        var seat = table?.Seats.SingleOrDefault(existing => existing.PersonaId == command.Actor.PersonaId);
        if (table is null || seat is null)
        {
            return Results.Failure(FailureKind.NotFound, "You are not sitting at this table.");
        }

        var hand = await _workflow.GetCurrentHandAsync(table, cancellationToken);
        if (_workflow.IsDealtIntoHand(table, hand, seat))
        {
            return Results.Failure(FailureKind.Conflict, "You can add chips once the current hand has finished.");
        }

        var summary = _workflow.GetEngine(table).GetSettingsSummary(table.SettingsJson);
        var newStack = seat.Stack + command.Amount;
        if (newStack < summary.MinimumBuyIn || newStack > summary.MaximumBuyIn)
        {
            return Results.Failure(
                FailureKind.Invalid,
                $"Your stack must end up between {summary.MinimumBuyIn} and {summary.MaximumBuyIn} credits (it is {seat.Stack}).",
                "amount");
        }

        var account = await _dbContext.Accounts.SingleAsync(existing => existing.Id == command.Actor.AccountId, cancellationToken);
        if (account.CurrentCredits < command.Amount)
        {
            return Results.Failure(FailureKind.Invalid, $"You only have {account.CurrentCredits} credits.", "amount");
        }

        _dbContext.CreditTransactions.Add(account.MoveCreditsToTable(Guid.NewGuid(), command.Amount, table.Id, _workflow.Now));
        var session = await _workflow.GetOpenSessionAsync(table.Id, command.Actor.PersonaId, cancellationToken);
        if (session is not null)
        {
            session.TotalBoughtIn += command.Amount;
        }

        seat.Stack = newStack;
        table.Touch();

        _workflow.QueueSeatChanged(table, seat, TableEventTypes.StackChanged);
        await _workflow.SaveAndNotifyAsync(cancellationToken);
        return Results.Success();
    }
}
