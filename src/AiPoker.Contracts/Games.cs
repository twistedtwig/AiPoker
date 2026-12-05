using AiPoker.Games.Abstractions;

namespace AiPoker.Contracts;

public sealed record GameTypeDto(Guid GameTypeId, string Name, string Category, string Description, int MinimumPlayers, int MaximumPlayers);

/// <summary>Who may sit at a table. Null limits mean no limit.</summary>
public sealed record TableRequirementsDto(int? MinimumLevel, int? MaximumLevel, long? MinimumAccountCredits, string AllowedPersonaTypes);

/// <param name="CanSit">Whether the caller's persona meets the table's requirements (seat availability aside).</param>
/// <param name="CannotSitReason">Why not, when <paramref name="CanSit"/> is false.</param>
public sealed record TableSummaryDto(
    Guid TableId,
    string Name,
    Guid GameTypeId,
    string GameTypeName,
    int MaximumSeats,
    int SeatsTaken,
    bool IsPublic,
    bool IsOpen,
    GameSettingsSummary GameInfo,
    Guid AreaId,
    string AreaName,
    TableRequirementsDto Requirements,
    bool CanSit,
    string? CannotSitReason);

public sealed record SeatDto(
    Guid SeatId,
    int SeatNumber,
    bool IsFree,
    Guid? PersonaId,
    string? PersonaName,
    bool IsAi,
    long Stack,
    string Status,
    int? Level = null);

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
    DateTimeOffset? NextHandStartsUtc,
    TableRequirementsDto? Requirements = null);

public sealed record TakeSeatRequest(int SeatNumber);

public sealed record BuyInRequest(long Amount);

public sealed record PlayerActionRequest(PlayerActionType ActionType, long Amount = 0);
