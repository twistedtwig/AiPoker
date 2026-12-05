using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Jobs;

/// <summary>
/// Runs one type of job. Handlers do their work by dispatching ordinary commands with the system actor, so everything
/// a job changes is validated and appears in the command log. They must be safe to run more than once.
/// </summary>
public interface IBackgroundJobHandler
{
    string JobType { get; }

    Task<ICommandResult> RunAsync(Guid? parameter, CancellationToken cancellationToken);
}
