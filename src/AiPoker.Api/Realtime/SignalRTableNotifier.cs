using System.Text.Json;
using System.Text.Json.Serialization;
using AiPoker.Application.Common;
using AiPoker.Contracts.Realtime;
using AiPoker.Games.Abstractions;
using Microsoft.AspNetCore.SignalR;

namespace AiPoker.Api.Realtime;

public sealed class SignalRTableNotifier : ITableNotifier
{
    public static readonly JsonSerializerOptions PayloadJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly IHubContext<GameHub> _hubContext;
    private readonly TimeProvider _timeProvider;

    public SignalRTableNotifier(IHubContext<GameHub> hubContext, TimeProvider timeProvider)
    {
        _hubContext = hubContext;
        _timeProvider = timeProvider;
    }

    public async Task PublishGameEventsAsync(
        Guid tableId,
        Guid? handId,
        IReadOnlyList<GameEvent> events,
        IReadOnlyDictionary<int, Guid> personaIdsBySeatNumber,
        CancellationToken cancellationToken)
    {
        foreach (var gameEvent in events)
        {
            var envelope = new TableEventEnvelope(
                tableId,
                handId,
                gameEvent.EventType,
                JsonSerializer.SerializeToElement(gameEvent, gameEvent.GetType(), PayloadJsonOptions),
                _timeProvider.GetUtcNow());

            if (gameEvent.Audience.IsEveryone)
            {
                await _hubContext.Clients.Group(GameHub.TableGroup(tableId)).SendAsync(GameHubContract.TableEvent, envelope, cancellationToken);
                continue;
            }

            if (gameEvent.Audience.SeatNumber is { } seatNumber && personaIdsBySeatNumber.TryGetValue(seatNumber, out var personaId))
            {
                await _hubContext.Clients.User(personaId.ToString()).SendAsync(GameHubContract.TableEvent, envelope, cancellationToken);
            }
        }
    }

    public async Task PublishTableEventAsync(Guid tableId, string eventType, object payload, CancellationToken cancellationToken)
    {
        var envelope = new TableEventEnvelope(
            tableId,
            null,
            eventType,
            JsonSerializer.SerializeToElement(payload, payload.GetType(), PayloadJsonOptions),
            _timeProvider.GetUtcNow());
        await _hubContext.Clients.Group(GameHub.TableGroup(tableId)).SendAsync(GameHubContract.TableEvent, envelope, cancellationToken);
    }

    public async Task PublishLobbyEventAsync(LobbyEventEnvelope lobbyEvent, CancellationToken cancellationToken)
    {
        await _hubContext.Clients.Group(GameHub.LobbyGroup).SendAsync(GameHubContract.LobbyEvent, lobbyEvent, cancellationToken);
    }
}
