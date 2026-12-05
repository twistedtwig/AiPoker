using System.Text.Json.Serialization;
using AiPoker.Contracts.Realtime;
using AiPoker.Web.Api;
using AiPoker.Web.Authentication;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Options;

namespace AiPoker.Web.Realtime;

public sealed class TableHubClient : ITableHubClient
{
    private readonly HubConnection _connection;

    public TableHubClient(IOptions<AiPokerApiOptions> apiOptions, IAccessTokenProvider accessTokenProvider)
    {
        var hubUri = new Uri(apiOptions.Value.GetBaseUri(), GameHubContract.HubPath.TrimStart('/'));
        _connection = new HubConnectionBuilder()
            .WithUrl(hubUri, options => options.AccessTokenProvider = () => accessTokenProvider.GetAccessTokenAsync())
            .WithAutomaticReconnect()
            .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .Build();

        _connection.On<TableEventEnvelope>(GameHubContract.TableEvent, RaiseTableEventAsync);
        _connection.On<LobbyEventEnvelope>(GameHubContract.LobbyEvent, RaiseLobbyEventAsync);
        _connection.Reconnected += RaiseReconnectedAsync;
    }

    public event Func<TableEventEnvelope, Task>? TableEventReceived;

    public event Func<LobbyEventEnvelope, Task>? LobbyEventReceived;

    public event Func<Task>? Reconnected;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_connection.State == HubConnectionState.Disconnected)
        {
            await _connection.StartAsync(cancellationToken);
        }
    }

    public Task SubscribeToTableAsync(Guid tableId, CancellationToken cancellationToken = default)
    {
        return _connection.InvokeAsync(GameHubContract.SubscribeToTable, tableId, cancellationToken);
    }

    public async Task UnsubscribeFromTableAsync(Guid tableId, CancellationToken cancellationToken = default)
    {
        if (_connection.State == HubConnectionState.Connected)
        {
            await _connection.InvokeAsync(GameHubContract.UnsubscribeFromTable, tableId, cancellationToken);
        }
    }

    public ValueTask DisposeAsync()
    {
        _connection.Reconnected -= RaiseReconnectedAsync;
        return _connection.DisposeAsync();
    }

    private Task RaiseTableEventAsync(TableEventEnvelope envelope)
    {
        return TableEventReceived?.Invoke(envelope) ?? Task.CompletedTask;
    }

    private Task RaiseLobbyEventAsync(LobbyEventEnvelope envelope)
    {
        return LobbyEventReceived?.Invoke(envelope) ?? Task.CompletedTask;
    }

    private Task RaiseReconnectedAsync(string? connectionId)
    {
        return Reconnected?.Invoke() ?? Task.CompletedTask;
    }
}
