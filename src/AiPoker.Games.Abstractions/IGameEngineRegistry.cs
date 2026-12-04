namespace AiPoker.Games.Abstractions;

public interface IGameEngineRegistry
{
    IReadOnlyList<GameTypeDefinition> FindGameTypes();

    ICardGameEngine GetEngine(Guid gameTypeId);

    bool Contains(Guid gameTypeId);
}

public sealed class GameEngineRegistry : IGameEngineRegistry
{
    private readonly Dictionary<Guid, ICardGameEngine> _engines;

    public GameEngineRegistry(IEnumerable<ICardGameEngine> engines)
    {
        _engines = engines.ToDictionary(engine => engine.Definition.Id);
    }

    public IReadOnlyList<GameTypeDefinition> FindGameTypes()
    {
        return _engines.Values.Select(engine => engine.Definition).OrderBy(definition => definition.Name).ToList();
    }

    public ICardGameEngine GetEngine(Guid gameTypeId)
    {
        if (!_engines.TryGetValue(gameTypeId, out var engine))
        {
            throw new KeyNotFoundException($"No game engine is registered for game type {gameTypeId}.");
        }

        return engine;
    }

    public bool Contains(Guid gameTypeId)
    {
        return _engines.ContainsKey(gameTypeId);
    }
}
