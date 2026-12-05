using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Common;

/// <summary>
/// The single entry point hosts use: validates a command or query against its AutoValidator profile (when one exists),
/// then runs it through the hoh executor so it is logged.
/// </summary>
public interface ICommandDispatcher
{
    Task<ICommandResult> ExecuteAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default) where TCommand : class, ICommand;

    Task<IQueryResult<TResult>> QueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : class, IQuery
        where TResult : class;
}
