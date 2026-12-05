using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Common;

/// <summary>A successful command that hands back a value the caller cannot query later, e.g. a one-time secret.</summary>
public sealed class CommandResultWithValue<T> : CommandResult
{
    public CommandResultWithValue(T value) : base(true)
    {
        Value = value;
    }

    public T Value { get; }
}
