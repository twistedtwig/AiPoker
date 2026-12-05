using AiPoker.Application.Common;
using AiPoker.Application.Progression;
using AiPoker.Games.Abstractions.Statistics;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Statistics.RecalculateCurrentXp;

public sealed class RecalculateCurrentXpCommandHandler : ICommandHandler<RecalculateCurrentXpCommand>
{
    private const int BatchSize = 500;

    private readonly IAppDbContext _dbContext;
    private readonly XpService _xpService;
    private readonly TimeProvider _timeProvider;

    public RecalculateCurrentXpCommandHandler(IAppDbContext dbContext, XpService xpService, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _xpService = xpService;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(RecalculateCurrentXpCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "XP is recalculated by the server.");
        }

        var today = StatisticsPeriods.ToDay(_timeProvider.GetUtcNow());
        var personaIds = await _dbContext.Personas
            .AsNoTracking()
            .Where(persona => persona.CurrentXp > 0 || persona.Level > 1)
            .Select(persona => persona.Id)
            .ToListAsync(cancellationToken);
        var updated = 0;
        foreach (var batch in personaIds.Chunk(BatchSize))
        {
            var personas = await _dbContext.Personas.Where(persona => batch.Contains(persona.Id)).ToListAsync(cancellationToken);
            foreach (var persona in personas)
            {
                await _xpService.RecalculateCurrentXpAsync(persona, today, cancellationToken);
                updated++;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new CommandResultWithValue<int>(updated);
    }
}
