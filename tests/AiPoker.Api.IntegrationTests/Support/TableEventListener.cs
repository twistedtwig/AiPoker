using System.Collections.Concurrent;
using AiPoker.Contracts.Realtime;
using Microsoft.AspNetCore.SignalR.Client;

namespace AiPoker.Api.IntegrationTests.Support;

public sealed class TableEventListener : IAsyncDisposable
{
    private readonly ConcurrentQueue<TableEventEnvelope> _events = new();

    public TableEventListener(HubConnection connection)
    {
        Connection = connection;
        connection.On<TableEventEnvelope>(GameHubContract.TableEvent, envelope => _events.Enqueue(envelope));
    }

    public HubConnection Connection { get; }

    public IReadOnlyList<TableEventEnvelope> Events => _events.ToList();

    public async Task SubscribeAsync(Guid tableId)
    {
        await Connection.InvokeAsync(GameHubContract.SubscribeToTable, tableId);
    }

    public async Task<TableEventEnvelope> WaitForAsync(string eventType, Func<TableEventEnvelope, bool>? predicate = null)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < deadline)
        {
            var match = _events.FirstOrDefault(envelope => envelope.EventType == eventType && (predicate is null || predicate(envelope)));
            if (match is not null)
            {
                return match;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException($"No {eventType} arrived. Received: {string.Join(", ", _events.Select(envelope => envelope.EventType))}");
    }

    public async ValueTask DisposeAsync()
    {
        await Connection.DisposeAsync();
    }
}
