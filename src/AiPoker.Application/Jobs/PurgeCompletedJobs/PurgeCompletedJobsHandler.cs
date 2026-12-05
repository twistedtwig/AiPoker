using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Jobs.PurgeCompletedJobs;

public sealed class PurgeCompletedJobsHandler : IBackgroundJobHandler
{
    private readonly ICommandDispatcher _dispatcher;

    public PurgeCompletedJobsHandler(ICommandDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public string JobType => BackgroundJobTypes.PurgeCompletedJobs;

    public Task<ICommandResult> RunAsync(Guid? parameter, CancellationToken cancellationToken)
    {
        return _dispatcher.ExecuteAsync(new PurgeCompletedJobsCommand(ActorContext.System), cancellationToken);
    }
}
