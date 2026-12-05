using AutoValidator.Interfaces;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.QueryCommandHandling;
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

public sealed class CommandDispatcher : ICommandDispatcher
{
    private readonly IQueryCommandExecutor _executor;
    private readonly IValidatorFactory _validatorFactory;

    public CommandDispatcher(IQueryCommandExecutor executor, IValidatorFactory validatorFactory)
    {
        _executor = executor;
        _validatorFactory = validatorFactory;
    }

    public async Task<ICommandResult> ExecuteAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default) where TCommand : class, ICommand
    {
        if (!SystemAdminCommandPolicy.IsAllowed(command))
        {
            return Results.Failure(FailureKind.Forbidden, SystemAdminCommandPolicy.RejectionMessage);
        }

        var validation = Validate(command);
        if (validation is not null && !validation.Success)
        {
            return Results.Invalid(validation);
        }

        return await _executor.ExecuteCommandAsync(command, cancellationToken);
    }

    public async Task<IQueryResult<TResult>> QueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
        where TQuery : class, IQuery
        where TResult : class
    {
        var validation = Validate(query);
        if (validation is not null && !validation.Success)
        {
            return new QueryResult<TResult>(false, null!, new FailureMessage(FailureKind.Invalid, validation));
        }

        return await _executor.ExecuteQueryAsync<TQuery, TResult>(query, cancellationToken);
    }

    private AutoValidator.Models.ValidationResult? Validate<T>(T item) where T : class
    {
        IClassValidator<T> validator;
        try
        {
            validator = _validatorFactory.Create<T>();
        }
        catch (ArgumentNullException)
        {
            return null;
        }

        return validator.Validate(item);
    }
}
