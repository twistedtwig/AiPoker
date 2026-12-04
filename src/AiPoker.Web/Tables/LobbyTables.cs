using AiPoker.Contracts;

namespace AiPoker.Web.Tables;

/// <param name="RequiresReload">True when the event mentions a table that is not in the list yet.</param>
public sealed record LobbyUpdate(IReadOnlyList<TableSummaryDto> Tables, bool RequiresReload);

public static class LobbyTables
{
    public static LobbyUpdate Apply(IReadOnlyList<TableSummaryDto> tables, LobbyEventEnvelope lobbyEvent)
    {
        var existing = tables.FirstOrDefault(table => table.TableId == lobbyEvent.TableId);
        if (existing is null)
        {
            return new LobbyUpdate(tables, lobbyEvent.IsOpen);
        }

        if (!lobbyEvent.IsOpen)
        {
            return new LobbyUpdate(tables.Where(table => table.TableId != lobbyEvent.TableId).ToList(), false);
        }

        var updated = existing with { SeatsTaken = lobbyEvent.SeatsTaken, MaximumSeats = lobbyEvent.MaximumSeats, IsOpen = true };
        return new LobbyUpdate(tables.Select(table => table.TableId == lobbyEvent.TableId ? updated : table).ToList(), false);
    }
}
