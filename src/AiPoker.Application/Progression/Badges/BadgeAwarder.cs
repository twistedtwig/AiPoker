using AiPoker.Application.Common;
using AiPoker.Domain.Progression;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Progression.Badges;

/// <summary>Adds (without saving) badge awards, respecting whether a badge can be won more than once.</summary>
public sealed class BadgeAwarder
{
    private readonly IAppDbContext _dbContext;
    private readonly IBadgeCatalog _catalog;

    public BadgeAwarder(IAppDbContext dbContext, IBadgeCatalog catalog)
    {
        _dbContext = dbContext;
        _catalog = catalog;
    }

    /// <summary>Returns the new award, or null when the badge is not repeatable and the persona already has it.</summary>
    public async Task<PersonaBadge?> AwardAsync(Guid personaId, Guid badgeId, Guid? sourceId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var badge = _catalog.GetBadge(badgeId) ?? throw new ArgumentException($"Badge {badgeId} is not defined.", nameof(badgeId));
        if (!badge.IsRepeatable)
        {
            var alreadyHas = _dbContext.PersonaBadges.Local.Any(existing => existing.PersonaId == personaId && existing.BadgeId == badgeId)
                || await _dbContext.PersonaBadges.AnyAsync(existing => existing.PersonaId == personaId && existing.BadgeId == badgeId, cancellationToken);
            if (alreadyHas)
            {
                return null;
            }
        }

        var award = new PersonaBadge { Id = Guid.NewGuid(), PersonaId = personaId, BadgeId = badgeId, SourceId = sourceId, AwardedUtc = now };
        _dbContext.PersonaBadges.Add(award);
        return award;
    }
}
