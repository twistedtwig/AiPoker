using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Statistics.CalculateHandStatistics;

public sealed class CalculateHandStatisticsJobHandler(ICommandDispatcher dispatcher) : CommandJobHandler(dispatcher)
{
    public override string JobType => BackgroundJobTypes.CalculateHandStatistics;

    protected override Task<ICommandResult> RunWithDispatcherAsync(ICommandDispatcher dispatcher, Guid? parameter, CancellationToken cancellationToken)
    {
        return dispatcher.ExecuteAsync(new CalculateHandStatisticsCommand(ActorContext.System, Require(parameter, JobType)), cancellationToken);
    }
}
