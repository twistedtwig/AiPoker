using System.Text.Json;

namespace AiPoker.Contracts.Realtime;

public sealed record TableEventEnvelope(
    Guid TableId,
    Guid? HandId,
    string EventType,
    JsonElement Payload,
    DateTimeOffset OccurredUtc);
