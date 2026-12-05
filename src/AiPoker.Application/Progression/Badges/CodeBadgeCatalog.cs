namespace AiPoker.Application.Progression.Badges;

/// <summary>Badges are still to be designed, so the list starts empty. Add definitions here with a fixed, never-reused Guid.</summary>
public sealed class CodeBadgeCatalog : IBadgeCatalog
{
    private static readonly IReadOnlyList<BadgeDefinition> Badges = [];

    public IReadOnlyList<BadgeDefinition> FindBadges()
    {
        return Badges;
    }

    public BadgeDefinition? GetBadge(Guid badgeId)
    {
        return Badges.FirstOrDefault(badge => badge.BadgeId == badgeId);
    }
}
