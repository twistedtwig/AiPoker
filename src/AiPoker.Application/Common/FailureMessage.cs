using AutoValidator.Models;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Common;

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
