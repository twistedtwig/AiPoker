namespace AiPoker.Games.Abstractions;

public sealed record GameTypeDefinition(
    Guid Id,
    string Name,
    string Category,
    string Description,
    int MinimumPlayers,
    int MaximumPlayers);
