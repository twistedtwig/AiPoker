using AiPoker.Application.Common;
using AiPoker.Application.Progression;
using AiPoker.Domain;
using AiPoker.Domain.Progression;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Statistics.ProcessTableSession;

public sealed class ProcessTableSessionCommandHandler : ICommandHandler<ProcessTableSessionCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly XpService _xpService;
    private readonly TimeProvider _timeProvider;

    public ProcessTableSessionCommandHandler(IAppDbContext dbContext, XpService xpService, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _xpService = xpService;
        _timeProvider = timeProvider;
    }

    public static bool IsGameWon(TableSession session)
    {
        return !session.IsOpen && session.HandsPlayed > XpRules.SessionMinimumHands && session.CashedOut > session.TotalBoughtIn;
    }

    public async Task<ICommandResult> ExecuteAsync(ProcessTableSessionCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Sessions are processed by the server.");
        }

        var session = await _dbContext.TableSessions.SingleOrDefaultAsync(existing => existing.Id == command.SessionId, cancellationToken);
        if (session is null)
        {
            return Results.Failure(FailureKind.NotFound, "Session not found.");
        }

        if (!IsGameWon(session))
        {
            return Results.Success();
        }

        var earnsXp = await _dbContext.Tables
            .Where(table => table.Id == session.TableId)
            .Join(_dbContext.Areas, table => table.AreaId, area => area.Id, (table, area) => area.EarnsXp)
            .SingleOrDefaultAsync(cancellationToken);
        var persona = await _dbContext.Personas.SingleOrDefaultAsync(existing => existing.Id == session.PersonaId, cancellationToken);
        if (!earnsXp || persona is null)
        {
            return Results.Success();
        }

        var opponentAverageLevel = session.SumOfOpponentAverageLevels / session.HandsPlayed;
        await _xpService.AwardAsync(persona, XpAwardReason.SessionWon, session.Id, XpRules.SessionWonXp, opponentAverageLevel, _timeProvider.GetUtcNow(), cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return Results.Success();
    }
}
