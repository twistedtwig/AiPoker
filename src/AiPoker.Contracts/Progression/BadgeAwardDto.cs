namespace AiPoker.Contracts.Progression;

public sealed record BadgeAwardDto(Guid BadgeId, string Name, string Description, DateTimeOffset AwardedUtc);
