using AiPoker.Application.Common;
using AiPoker.Domain;
using HoH.Architecture.CQRS.Command;

namespace AiPoker.Application.Tables.EnsureTable;

/// <summary>Creates the table the site starts with, if it does not exist yet.</summary>
public sealed record EnsureTableCommand(
    ActorContext Actor,
    Guid TableId,
    string Name,
    Guid GameTypeId,
    int MaximumSeats,
    bool IsPublic,
    bool IsOpen,
    string? SettingsJson,
    Guid? AreaId = null,
    int? MinimumLevel = null,
    int? MaximumLevel = null,
    long? MinimumAccountCredits = null,
    AllowedPersonaTypes AllowedPersonaTypes = AllowedPersonaTypes.Any) : ICommand;
