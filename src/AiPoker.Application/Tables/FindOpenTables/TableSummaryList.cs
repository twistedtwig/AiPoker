using AiPoker.Contracts.Tables;

namespace AiPoker.Application.Tables.FindOpenTables;

public sealed class TableSummaryList(IReadOnlyList<TableSummaryDto> items)
{
    public IReadOnlyList<TableSummaryDto> Items { get; } = items;
}
