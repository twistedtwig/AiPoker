using AiPoker.Application.Common;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Statistics.RollUpPersonaStatistics;

public sealed class RollUpPersonaStatisticsCommandHandler : ICommandHandler<RollUpPersonaStatisticsCommand>
{
    private readonly HandOutcomeStatistics _outcomes;
    private readonly IEnumerable<IGameStatisticsModule> _modules;
    private readonly TimeProvider _timeProvider;

    public RollUpPersonaStatisticsCommandHandler(HandOutcomeStatistics outcomes, IEnumerable<IGameStatisticsModule> modules, TimeProvider timeProvider)
    {
        _outcomes = outcomes;
        _modules = modules;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(RollUpPersonaStatisticsCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Statistics are calculated by the server.");
        }

        var now = _timeProvider.GetUtcNow();
        await _outcomes.RollUpAsync(command.PersonaId, now, cancellationToken);
        foreach (var module in _modules)
        {
            await module.RollUpAsync(command.PersonaId, now, cancellationToken);
        }

        return Results.Success();
    }
}
