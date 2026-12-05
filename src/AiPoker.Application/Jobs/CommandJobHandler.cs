using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Jobs;

public abstract class CommandJobHandler : IBackgroundJobHandler
{
    private readonly ICommandDispatcher _dispatcher;

    protected CommandJobHandler(ICommandDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public abstract string JobType { get; }

    public async Task<ICommandResult> RunAsync(Guid? parameter, CancellationToken cancellationToken)
    {
        return await RunWithDispatcherAsync(_dispatcher, parameter, cancellationToken);
    }

    protected abstract Task<ICommandResult> RunWithDispatcherAsync(ICommandDispatcher dispatcher, Guid? parameter, CancellationToken cancellationToken);

    protected static Guid Require(Guid? parameter, string jobType)
    {
        return parameter ?? throw new InvalidOperationException($"{jobType} jobs need an id parameter.");
    }
}
