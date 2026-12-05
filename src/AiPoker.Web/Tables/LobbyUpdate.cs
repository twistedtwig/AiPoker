using AiPoker.Contracts.Tables;

namespace AiPoker.Web.Tables;

/// <param name="RequiresReload">True when the event mentions a table that is not in the list yet.</param>
public sealed record LobbyUpdate(IReadOnlyList<TableSummaryDto> Tables, bool RequiresReload);
