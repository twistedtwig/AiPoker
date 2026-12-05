using AiPoker.Api.Auth;
using AiPoker.Application.Common;
using AiPoker.Application.Tables.IsTableMember;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AiPoker.Api.Realtime;

/// <summary>
/// Push channel for website and API clients. Connections join the lobby automatically; a table's events are only
/// delivered after the persona has joined that table and subscribed.
/// </summary>
[Authorize]
public sealed class GameHub : Hub
{
    public const string LobbyGroup = "lobby";

    private readonly ICommandDispatcher _dispatcher;
    private readonly TableSubscriptions _subscriptions;

    public GameHub(ICommandDispatcher dispatcher, TableSubscriptions subscriptions)
    {
        _dispatcher = dispatcher;
        _subscriptions = subscriptions;
    }

    public static string TableGroup(Guid tableId)
    {
        return $"table:{tableId}";
    }

    public override async Task OnConnectedAsync()
    {
        var actor = Context.User!.GetActor();
        _subscriptions.AddConnection(actor.PersonaId, Context.ConnectionId);
        await Groups.AddToGroupAsync(Context.ConnectionId, LobbyGroup);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _subscriptions.RemoveConnection(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    public async Task SubscribeToTable(Guid tableId)
    {
        var actor = Context.User!.GetActor();
        var membership = await _dispatcher.QueryAsync<IsTableMemberQuery, TableMembership>(new IsTableMemberQuery(tableId, actor.PersonaId));
        if (!membership.Success || !membership.Result.IsMember)
        {
            throw new HubException("Join the table before subscribing to it.");
        }

        _subscriptions.AddTable(Context.ConnectionId, tableId);
        await Groups.AddToGroupAsync(Context.ConnectionId, TableGroup(tableId));
    }

    public async Task UnsubscribeFromTable(Guid tableId)
    {
        _subscriptions.RemoveTable(Context.ConnectionId, tableId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, TableGroup(tableId));
    }
}
