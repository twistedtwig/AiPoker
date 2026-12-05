using AiPoker.Games.Abstractions;

namespace AiPoker.Contracts.Tables;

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
