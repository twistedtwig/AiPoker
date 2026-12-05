using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Statistics;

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

public sealed class CalculateHandStatisticsJobHandler(ICommandDispatcher dispatcher) : CommandJobHandler(dispatcher)
{
    public override string JobType => BackgroundJobTypes.CalculateHandStatistics;

    protected override Task<ICommandResult> RunWithDispatcherAsync(ICommandDispatcher dispatcher, Guid? parameter, CancellationToken cancellationToken)
    {
        return dispatcher.ExecuteAsync(new CalculateHandStatisticsCommand(ActorContext.System, Require(parameter, JobType)), cancellationToken);
    }
}

public sealed class RollUpPersonaStatisticsJobHandler(ICommandDispatcher dispatcher) : CommandJobHandler(dispatcher)
{
    public override string JobType => BackgroundJobTypes.RollUpPersonaStatistics;

    protected override Task<ICommandResult> RunWithDispatcherAsync(ICommandDispatcher dispatcher, Guid? parameter, CancellationToken cancellationToken)
    {
        return dispatcher.ExecuteAsync(new RollUpPersonaStatisticsCommand(ActorContext.System, Require(parameter, JobType)), cancellationToken);
    }
}

public sealed class RebuildPersonaStatisticsJobHandler(ICommandDispatcher dispatcher) : CommandJobHandler(dispatcher)
{
    public override string JobType => BackgroundJobTypes.RebuildPersonaStatistics;

    protected override Task<ICommandResult> RunWithDispatcherAsync(ICommandDispatcher dispatcher, Guid? parameter, CancellationToken cancellationToken)
    {
        return dispatcher.ExecuteAsync(new RebuildPersonaStatisticsCommand(ActorContext.System, Require(parameter, JobType)), cancellationToken);
    }
}

public sealed class ProcessTableSessionJobHandler(ICommandDispatcher dispatcher) : CommandJobHandler(dispatcher)
{
    public override string JobType => BackgroundJobTypes.ProcessTableSession;

    protected override Task<ICommandResult> RunWithDispatcherAsync(ICommandDispatcher dispatcher, Guid? parameter, CancellationToken cancellationToken)
    {
        return dispatcher.ExecuteAsync(new ProcessTableSessionCommand(ActorContext.System, Require(parameter, JobType)), cancellationToken);
    }
}

public sealed class RecalculateCurrentXpJobHandler(ICommandDispatcher dispatcher) : CommandJobHandler(dispatcher)
{
    public override string JobType => BackgroundJobTypes.RecalculateCurrentXp;

    protected override Task<ICommandResult> RunWithDispatcherAsync(ICommandDispatcher dispatcher, Guid? parameter, CancellationToken cancellationToken)
    {
        return dispatcher.ExecuteAsync(new RecalculateCurrentXpCommand(ActorContext.System), cancellationToken);
    }
}
