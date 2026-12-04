using AutoValidator.Models;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Common;

public enum FailureKind
{
    Invalid = 0,
    NotFound = 1,
    Forbidden = 2,
    Conflict = 3,
}

/// <summary>A command or query failure with enough information for the host to choose a response code.</summary>
public sealed class FailureMessage : IMessage
{
    public FailureMessage(FailureKind kind, ValidationResult validation)
    {
        Kind = kind;
        Validation = validation;
    }

    public FailureKind Kind { get; }

    public ValidationResult Validation { get; }

    public string? Text => string.Join(" ", Validation.Errors.SelectMany(error => error.Value));
}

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

    public static FailureMessage? FindFailure(this IResult result)
    {
        return result.Messages.OfType<FailureMessage>().FirstOrDefault();
    }
}

/// <summary>A successful command that hands back a value the caller cannot query later, e.g. a one-time secret.</summary>
public sealed class CommandResultWithValue<T> : CommandResult
{
    public CommandResultWithValue(T value) : base(true)
    {
        Value = value;
    }

    public T Value { get; }
}
