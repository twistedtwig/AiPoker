namespace AiPoker.Application.Progression.Badges;

/// <summary>The badges that exist. Defined in code; awarded badges refer to them by id.</summary>
public interface IBadgeCatalog
{
    IReadOnlyList<BadgeDefinition> FindBadges();

    BadgeDefinition? GetBadge(Guid badgeId);
}
