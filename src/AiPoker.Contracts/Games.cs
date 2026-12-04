using AiPoker.Games.Abstractions;

namespace AiPoker.Contracts;

public sealed record GameTypeDto(Guid GameTypeId, string Name, string Category, string Description, int MinimumPlayers, int MaximumPlayers);

public sealed record TableSummaryDto(
    Guid TableId,
    string Name,
    Guid GameTypeId,
    string GameTypeName,
    int MaximumSeats,
    int SeatsTaken,
    bool IsPublic,
    bool IsOpen,
    GameSettingsSummary GameInfo);

public sealed record SeatDto(
    Guid SeatId,
    int SeatNumber,
    bool IsFree,
    Guid? PersonaId,
    string? PersonaName,
    bool IsAi,
    long Stack,
    string Status);

/// <param name="Hand">The current hand as the caller is allowed to see it, or null between hands.</param>
public sealed record TableDetailDto(
    Guid TableId,
    string Name,
    Guid GameTypeId,
    string GameTypeName,
    int MinimumPlayers,
    int MaximumSeats,
    bool IsPublic,
    bool IsOpen,
    GameSettingsSummary GameInfo,
    IReadOnlyList<SeatDto> Seats,
    int? MySeatNumber,
    object? Hand,
    DateTimeOffset? ActionDeadlineUtc,
    DateTimeOffset? NextHandStartsUtc);

public sealed record TakeSeatRequest(int SeatNumber);

public sealed record BuyInRequest(long Amount);

public sealed record PlayerActionRequest(PlayerActionType ActionType, long Amount = 0);

public sealed record RankingDto(int Position, Guid PersonaId, string PersonaName, bool IsAi, long NetCredits, int HandsPlayed);
