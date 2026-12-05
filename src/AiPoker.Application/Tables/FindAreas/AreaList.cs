using AiPoker.Contracts.Progression;

namespace AiPoker.Application.Tables.FindAreas;

public sealed class AreaList(IReadOnlyList<AreaDto> items)
{
    public IReadOnlyList<AreaDto> Items { get; } = items;
}
