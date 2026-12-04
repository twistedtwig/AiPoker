using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace AiPoker.Api.Realtime;

/// <summary>
/// Tracks which connections belong to which persona and which tables they subscribed to, so a persona that leaves a
/// table stops receiving its events straight away.
/// </summary>
public sealed class TableSubscriptions
{
    private readonly IHubContext<GameHub> _hubContext;
    private readonly ConcurrentDictionary<string, Guid> _personaIdsByConnectionId = new();
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, byte>> _tableIdsByConnectionId = new();

    public TableSubscriptions(IHubContext<GameHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public void AddConnection(Guid personaId, string connectionId)
    {
        _personaIdsByConnectionId[connectionId] = personaId;
    }

    public void RemoveConnection(string connectionId)
    {
        _personaIdsByConnectionId.TryRemove(connectionId, out _);
        _tableIdsByConnectionId.TryRemove(connectionId, out _);
    }

    public void AddTable(string connectionId, Guid tableId)
    {
        _tableIdsByConnectionId.GetOrAdd(connectionId, _ => new ConcurrentDictionary<Guid, byte>())[tableId] = 0;
    }

    public void RemoveTable(string connectionId, Guid tableId)
    {
        if (_tableIdsByConnectionId.TryGetValue(connectionId, out var tables))
        {
            tables.TryRemove(tableId, out _);
        }
    }

    public async Task RemovePersonaFromTableAsync(Guid personaId, Guid tableId, CancellationToken cancellationToken)
    {
        var connectionIds = _personaIdsByConnectionId
            .Where(pair => pair.Value == personaId)
            .Select(pair => pair.Key)
            .ToList();
        foreach (var connectionId in connectionIds)
        {
            RemoveTable(connectionId, tableId);
            await _hubContext.Groups.RemoveFromGroupAsync(connectionId, GameHub.TableGroup(tableId), cancellationToken);
        }
    }
}
