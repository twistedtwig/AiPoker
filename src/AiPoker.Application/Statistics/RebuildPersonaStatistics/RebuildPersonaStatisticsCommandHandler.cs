using AiPoker.Application.Common;
using AiPoker.Application.Progression;
using AiPoker.Games.Abstractions.Statistics;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Statistics.RebuildPersonaStatistics;

public sealed class RebuildPersonaStatisticsCommandHandler : ICommandHandler<RebuildPersonaStatisticsCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly HandOutcomeStatistics _outcomes;
    private readonly IEnumerable<IGameStatisticsModule> _modules;
    private readonly XpService _xpService;
    private readonly TimeProvider _timeProvider;

    public RebuildPersonaStatisticsCommandHandler(
        IAppDbContext dbContext,
        HandOutcomeStatistics outcomes,
        IEnumerable<IGameStatisticsModule> modules,
        XpService xpService,
        TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _outcomes = outcomes;
        _modules = modules;
        _xpService = xpService;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(RebuildPersonaStatisticsCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Statistics are rebuilt by the server.");
        }

        var persona = await _dbContext.Personas.SingleOrDefaultAsync(existing => existing.Id == command.PersonaId, cancellationToken);
        if (persona is null)
        {
            return Results.Failure(FailureKind.NotFound, "Persona not found.");
        }

        var now = _timeProvider.GetUtcNow();
        await _outcomes.ResetAsync(persona.Id, cancellationToken);
        foreach (var module in _modules)
        {
            await module.ResetAsync(persona.Id, cancellationToken);
        }

        await _outcomes.RollUpAsync(persona.Id, now, cancellationToken);
        foreach (var module in _modules)
        {
            await module.RollUpAsync(persona.Id, now, cancellationToken);
        }

        await _xpService.RebalanceAsync(persona, StatisticsPeriods.ToDay(now), cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Results.Success();
    }
}
