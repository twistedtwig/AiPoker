using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Statistics.ProcessTableSession;

public sealed class ProcessTableSessionJobHandler(ICommandDispatcher dispatcher) : CommandJobHandler(dispatcher)
{
    public override string JobType => BackgroundJobTypes.ProcessTableSession;

    protected override Task<ICommandResult> RunWithDispatcherAsync(ICommandDispatcher dispatcher, Guid? parameter, CancellationToken cancellationToken)
    {
        return dispatcher.ExecuteAsync(new ProcessTableSessionCommand(ActorContext.System, Require(parameter, JobType)), cancellationToken);
    }
}
