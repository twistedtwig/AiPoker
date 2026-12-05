using AiPoker.Contracts.Realtime;
using AiPoker.Web.Realtime;

namespace AiPoker.Web.Tests.Support;

public sealed class FakeTableHubClient : ITableHubClient
{
    public event Func<TableEventEnvelope, Task>? TableEventReceived;

    public event Func<LobbyEventEnvelope, Task>? LobbyEventReceived;

    public event Func<Task>? Reconnected;

    public bool IsStarted { get; private set; }

    public bool IsDisposed { get; private set; }

    public List<Guid> SubscribedTableIds { get; } = [];

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        IsStarted = true;
        return Task.CompletedTask;
    }

    public Task SubscribeToTableAsync(Guid tableId, CancellationToken cancellationToken = default)
    {
        SubscribedTableIds.Add(tableId);
        return Task.CompletedTask;
    }

    public Task UnsubscribeFromTableAsync(Guid tableId, CancellationToken cancellationToken = default)
    {
        SubscribedTableIds.Remove(tableId);
        return Task.CompletedTask;
    }

    public Task PublishTableEventAsync(TableEventEnvelope envelope)
    {
        return TableEventReceived?.Invoke(envelope) ?? Task.CompletedTask;
    }

    public Task PublishLobbyEventAsync(LobbyEventEnvelope envelope)
    {
        return LobbyEventReceived?.Invoke(envelope) ?? Task.CompletedTask;
    }

    public Task ReconnectAsync()
    {
        return Reconnected?.Invoke() ?? Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        IsDisposed = true;
        return ValueTask.CompletedTask;
    }
}
