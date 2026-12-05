namespace AiPoker.Contracts.Tables;

public sealed record GameTypeDto(Guid GameTypeId, string Name, string Category, string Description, int MinimumPlayers, int MaximumPlayers);
