using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Statistics.RebuildPersonaStatistics;

public sealed class RebuildPersonaStatisticsJobHandler(ICommandDispatcher dispatcher) : CommandJobHandler(dispatcher)
{
    public override string JobType => BackgroundJobTypes.RebuildPersonaStatistics;

    protected override Task<ICommandResult> RunWithDispatcherAsync(ICommandDispatcher dispatcher, Guid? parameter, CancellationToken cancellationToken)
    {
        return dispatcher.ExecuteAsync(new RebuildPersonaStatisticsCommand(ActorContext.System, Require(parameter, JobType)), cancellationToken);
    }
}
