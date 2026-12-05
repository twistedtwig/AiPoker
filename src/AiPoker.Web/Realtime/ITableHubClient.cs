using AiPoker.Contracts.Realtime;

namespace AiPoker.Web.Realtime;

/// <summary>One SignalR connection to the API's game hub, authenticated with the signed-in user's bearer token.</summary>
public interface ITableHubClient : IAsyncDisposable
{
    event Func<TableEventEnvelope, Task>? TableEventReceived;

    event Func<LobbyEventEnvelope, Task>? LobbyEventReceived;

    /// <summary>Raised after an automatic reconnect; table subscriptions must be renewed.</summary>
    event Func<Task>? Reconnected;

    Task StartAsync(CancellationToken cancellationToken = default);

    Task SubscribeToTableAsync(Guid tableId, CancellationToken cancellationToken = default);

    Task UnsubscribeFromTableAsync(Guid tableId, CancellationToken cancellationToken = default);
}
