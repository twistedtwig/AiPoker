using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Tables.JoinTable;

public sealed class JoinTableCommandHandler : ICommandHandler<JoinTableCommand>
{
    private readonly TableWorkflow _workflow;

    public JoinTableCommandHandler(TableWorkflow workflow)
    {
        _workflow = workflow;
    }

    public async Task<ICommandResult> ExecuteAsync(JoinTableCommand command, CancellationToken cancellationToken)
    {
        var persona = await _workflow.GetActivePersonaAsync(command.Actor, cancellationToken);
        if (persona is null)
        {
            return Results.Failure(FailureKind.Forbidden, "Your persona is not active.");
        }

        var table = await _workflow.GetTableAsync(command.TableId, cancellationToken);
        if (table is null || !table.IsPublic)
        {
            return Results.Failure(FailureKind.NotFound, "Table not found.");
        }

        if (!table.IsOpen)
        {
            return Results.Failure(FailureKind.Conflict, "This table is closed.");
        }

        await _workflow.EnsureObserverAsync(table, persona, cancellationToken);
        await _workflow.SaveAndNotifyAsync(cancellationToken);
        return Results.Success();
    }
}
