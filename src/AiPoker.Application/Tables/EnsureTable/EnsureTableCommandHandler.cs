using AiPoker.Application.Common;
using AiPoker.Domain;
using AiPoker.Games.Abstractions;
using HoH.Architecture.CQRS.Command;
using HoH.Architecture.CQRS.Shared.Results;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Tables.EnsureTable;

public sealed class EnsureTableCommandHandler : ICommandHandler<EnsureTableCommand>
{
    private readonly IAppDbContext _dbContext;
    private readonly IGameEngineRegistry _registry;
    private readonly TimeProvider _timeProvider;

    public EnsureTableCommandHandler(IAppDbContext dbContext, IGameEngineRegistry registry, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _registry = registry;
        _timeProvider = timeProvider;
    }

    public async Task<ICommandResult> ExecuteAsync(EnsureTableCommand command, CancellationToken cancellationToken)
    {
        if (!command.Actor.IsSystem)
        {
            return Results.Failure(FailureKind.Forbidden, "Only the system can create tables at the moment.");
        }

        var existing = await _dbContext.Tables.SingleOrDefaultAsync(table => table.Name == command.Name, cancellationToken);
        if (existing is not null)
        {
            return new CommandResultWithGuidId(true, existing.Id);
        }

        if (!_registry.Contains(command.GameTypeId))
        {
            return Results.Failure(FailureKind.Invalid, "Unknown game type.", "gameTypeId");
        }

        var engine = _registry.GetEngine(command.GameTypeId);
        var settingsJson = command.SettingsJson ?? engine.CreateDefaultSettingsJson();
        var settingsErrors = engine.ValidateSettings(settingsJson);
        if (settingsErrors.Count > 0)
        {
            return Results.Failure(FailureKind.Invalid, string.Join(" ", settingsErrors), "settingsJson");
        }

        if (command.MaximumSeats > engine.Definition.MaximumPlayers)
        {
            return Results.Failure(FailureKind.Invalid, $"{engine.Definition.Name} allows at most {engine.Definition.MaximumPlayers} seats.", "maximumSeats");
        }

        var areaId = command.AreaId ?? Area.PublicAreaId;
        if (!await _dbContext.Areas.AnyAsync(area => area.Id == areaId, cancellationToken))
        {
            return Results.Failure(FailureKind.Invalid, "Unknown area.", "areaId");
        }

        if (command.MinimumLevel is not null && command.MaximumLevel is not null && command.MinimumLevel > command.MaximumLevel)
        {
            return Results.Failure(FailureKind.Invalid, "The minimum level cannot be above the maximum level.", "minimumLevel");
        }

        var table = new Table
        {
            Id = command.TableId,
            Name = command.Name,
            GameTypeId = command.GameTypeId,
            MinimumPlayers = engine.Definition.MinimumPlayers,
            MaximumSeats = command.MaximumSeats,
            IsPublic = command.IsPublic,
            IsOpen = command.IsOpen,
            AreaId = areaId,
            MinimumLevel = command.MinimumLevel,
            MaximumLevel = command.MaximumLevel,
            MinimumAccountCredits = command.MinimumAccountCredits,
            AllowedPersonaTypes = command.AllowedPersonaTypes,
            SettingsJson = settingsJson,
            CreatedUtc = _timeProvider.GetUtcNow(),
            Version = Guid.NewGuid(),
            Seats = Enumerable.Range(1, command.MaximumSeats)
                .Select(seatNumber => new Seat { Id = Guid.NewGuid(), TableId = command.TableId, SeatNumber = seatNumber })
                .ToList(),
        };
        _dbContext.Tables.Add(table);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new CommandResultWithGuidId(true, table.Id);
    }
}
