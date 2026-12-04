using System.Text.Json.Serialization;

namespace AiPoker.Games.Abstractions;

public abstract record GameEvent
{
    [JsonIgnore]
    public EventAudience Audience { get; init; } = EventAudience.Everyone;

    public string EventType => GetType().Name;
}
