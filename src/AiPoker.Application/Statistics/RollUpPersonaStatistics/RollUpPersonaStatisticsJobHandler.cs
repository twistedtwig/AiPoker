using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Statistics.RollUpPersonaStatistics;

public sealed class RollUpPersonaStatisticsJobHandler(ICommandDispatcher dispatcher) : CommandJobHandler(dispatcher)
{
    public override string JobType => BackgroundJobTypes.RollUpPersonaStatistics;

    protected override Task<ICommandResult> RunWithDispatcherAsync(ICommandDispatcher dispatcher, Guid? parameter, CancellationToken cancellationToken)
    {
        return dispatcher.ExecuteAsync(new RollUpPersonaStatisticsCommand(ActorContext.System, Require(parameter, JobType)), cancellationToken);
    }
}
