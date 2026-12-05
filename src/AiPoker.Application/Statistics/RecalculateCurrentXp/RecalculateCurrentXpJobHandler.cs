using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Statistics.RecalculateCurrentXp;

public sealed class RecalculateCurrentXpJobHandler(ICommandDispatcher dispatcher) : CommandJobHandler(dispatcher)
{
    public override string JobType => BackgroundJobTypes.RecalculateCurrentXp;

    protected override Task<ICommandResult> RunWithDispatcherAsync(ICommandDispatcher dispatcher, Guid? parameter, CancellationToken cancellationToken)
    {
        return dispatcher.ExecuteAsync(new RecalculateCurrentXpCommand(ActorContext.System), cancellationToken);
    }
}
