namespace AiPoker.Games.Abstractions;

public interface IGameEngineRegistry
{
    IReadOnlyList<GameTypeDefinition> FindGameTypes();

    ICardGameEngine GetEngine(Guid gameTypeId);

    bool Contains(Guid gameTypeId);
}
