using AiPoker.Contracts.Realtime;
using AiPoker.Games.Abstractions;

namespace AiPoker.Application.Common;

/// <summary>
/// Pushes changes to the people allowed to see them. Game events addressed to a seat only go to the persona sitting
/// there; everything else goes to people who have joined the table. Nothing goes to anyone outside the table.
/// </summary>
public interface ITableNotifier
{
    Task PublishGameEventsAsync(
        Guid tableId,
        Guid? handId,
        IReadOnlyList<GameEvent> events,
        IReadOnlyDictionary<int, Guid> personaIdsBySeatNumber,
        CancellationToken cancellationToken);

    Task PublishTableEventAsync(Guid tableId, string eventType, object payload, CancellationToken cancellationToken);

    Task PublishLobbyEventAsync(LobbyEventEnvelope lobbyEvent, CancellationToken cancellationToken);
}
