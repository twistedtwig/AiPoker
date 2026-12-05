using AiPoker.Games.Abstractions;

namespace AiPoker.Contracts.Tables;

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
