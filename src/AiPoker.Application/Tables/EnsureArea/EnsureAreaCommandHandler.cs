using AiPoker.Application.Common;
using AiPoker.Domain;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables.EnsureArea;

public sealed class EnsureAreaCommandHandler : ICommandHandler<EnsureAreaCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public EnsureAreaCommandHandler(IAppDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(EnsureAreaCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Only the system can create areas at the moment.");
        }

        if (!await _dbContext.Areas.AnyAsync(area => area.Id == command.AreaId, cancellationToken))
        {
            _dbContext.Areas.Add(new Area
            {
                Id = command.AreaId,
                Type = command.Type,
                Name = command.Name,
                EarnsXp = command.EarnsXp,
                IsActive = true,
                CreatedUtc = _timeProvider.GetUtcNow(),
            });
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return new CommandResultWithGuidId(true, command.AreaId);
    }
}
