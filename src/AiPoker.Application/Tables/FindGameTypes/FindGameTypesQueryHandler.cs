using AiPoker.Application.Common;
using AiPoker.Contracts.Tables;
using AiPoker.Games.Abstractions;
using HoH.Architecture.CQRS.Query;
using HoH.Architecture.CQRS.Shared.Results;

namespace AiPoker.Application.Tables.FindGameTypes;

public sealed class FindGameTypesQueryHandler : IQueryHandler<FindGameTypesQuery, GameTypeList>
{
    private readonly IGameEngineRegistry _registry;

    public FindGameTypesQueryHandler(IGameEngineRegistry registry)
    {
        _registry = registry;
    }

    public Task<IQueryResult<GameTypeList>> ExecuteAsync(FindGameTypesQuery query, CancellationToken cancellationToken)
    {
        var items = _registry.FindGameTypes()
            .Select(definition => new GameTypeDto(definition.Id, definition.Name, definition.Category, definition.Description, definition.MinimumPlayers, definition.MaximumPlayers))
            .ToList();
        return Task.FromResult(Results.Found(new GameTypeList(items)));
    }
}
