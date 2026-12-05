namespace AiPoker.Application.Progression.Badges;

/// <param name="IsRepeatable">When true a persona can be awarded the badge more than once.</param>
public sealed record BadgeDefinition(Guid BadgeId, string Name, string Description, bool IsRepeatable);
