using AiPoker.Application.Common;
using AiPoker.Application.Jobs;
using AiPoker.Application.Progression;
using AiPoker.Domain;
using AiPoker.Domain.Progression;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AiPoker.Application.Statistics.CalculateHandStatistics;

public sealed class CalculateHandStatisticsCommandHandler : ICommandHandler<CalculateHandStatisticsCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly HandOutcomeStatistics _outcomes;
    private readonly IEnumerable<IGameStatisticsModule> _modules;
    private readonly XpService _xpService;
    private readonly IBackgroundJobScheduler _scheduler;
    private readonly TimeProvider _timeProvider;
    private readonly BackgroundJobOptions _options;

    public CalculateHandStatisticsCommandHandler(
        IAppDbContext dbContext,
        HandOutcomeStatistics outcomes,
        IEnumerable<IGameStatisticsModule> modules,
        XpService xpService,
        IBackgroundJobScheduler scheduler,
        TimeProvider timeProvider,
        IOptions<BackgroundJobOptions> options)
    {
        _dbContext = dbContext;
        _outcomes = outcomes;
        _modules = modules;
        _xpService = xpService;
        _scheduler = scheduler;
        _timeProvider = timeProvider;
        _options = options.Value;
    }

    public async Task<ICommandResult> ExecuteAsync(CalculateHandStatisticsCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Statistics are calculated by the server.");
        }

        var hand = await _dbContext.Hands.SingleOrDefaultAsync(existing => existing.Id == command.HandId, cancellationToken);
        if (hand is null)
        {
            return Results.Failure(FailureKind.NotFound, "Hand not found.");
        }

        if (hand.StatisticsProcessedUtc is not null || hand.Status != HandStatus.Complete)
        {
            return Results.Success();
        }

        var now = _timeProvider.GetUtcNow();
        var results = await _dbContext.HandResults.Where(result => result.HandId == hand.Id).ToListAsync(cancellationToken);
        foreach (var result in results)
        {
            await _outcomes.AddToAllTimeTotalsAsync(result, cancellationToken);
        }

        foreach (var module in _modules.Where(module => results.Count > 0 && module.Handles(results[0].GameTypeId)))
        {
            await module.RecordHandAsync(hand, results, cancellationToken);
        }

        var personaIds = results.Select(result => result.PersonaId).ToList();
        var personas = await _dbContext.Personas.Where(persona => personaIds.Contains(persona.Id)).ToDictionaryAsync(persona => persona.Id, cancellationToken);
        foreach (var result in results.Where(result => result.IsWinner && result.EarnsXp && personas.ContainsKey(result.PersonaId)))
        {
            await _xpService.AwardAsync(personas[result.PersonaId], XpAwardReason.HandWon, hand.Id, XpRules.HandWonXp, result.OpponentAverageLevel, now, cancellationToken);
        }

        foreach (var personaId in personaIds.Distinct())
        {
            await _scheduler.ScheduleDebouncedAsync(
                BackgroundJobTypes.RollUpPersonaStatistics,
                personaId,
                TimeSpan.FromSeconds(_options.StatisticsBackoffSeconds),
                TimeSpan.FromSeconds(_options.StatisticsMaximumDelaySeconds),
                cancellationToken);
        }

        hand.StatisticsProcessedUtc = now;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Results.Success();
    }
}
