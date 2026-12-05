using AutoValidator.Models;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Common;

public static class Results
{
    public const string GeneralErrorKey = "general";

    public static ICommandResult Success()
    {
        return new CommandResult(true);
    }

    public static ICommandResult Failure(FailureKind kind, string message, string property = GeneralErrorKey)
    {
        return new CommandResult(false, new FailureMessage(kind, ValidationResult.Failure(property, message)));
    }

    public static ICommandResult Invalid(ValidationResult validation)
    {
        return new CommandResult(false, new FailureMessage(FailureKind.Invalid, validation));
    }

    public static IQueryResult<T> Found<T>(T result) where T : class
    {
        return new QueryResult<T>(true, result);
    }

    public static IQueryResult<T> QueryFailure<T>(FailureKind kind, string message) where T : class
    {
        return new QueryResult<T>(false, null!, new FailureMessage(kind, ValidationResult.Failure(GeneralErrorKey, message)));
    }

    public static FailureMessage? GetFailure(this IResult result)
    {
        return result.Messages.OfType<FailureMessage>().FirstOrDefault();
    }
}
