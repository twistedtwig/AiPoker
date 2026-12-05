using AiPoker.Contracts.Tables;

namespace AiPoker.Application.Tables.FindGameTypes;

public sealed class GameTypeList(IReadOnlyList<GameTypeDto> items)
{
    public IReadOnlyList<GameTypeDto> Items { get; } = items;
}
