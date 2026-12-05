namespace AiPoker.Domain.Progression;

/// <summary>A badge a persona was awarded. Badge definitions live in code; repeatable badges can appear more than once.</summary>
public class PersonaBadge
{
    public Guid Id { get; set; }

    public Guid PersonaId { get; set; }

    public Guid BadgeId { get; set; }

    public Guid? SourceId { get; set; }

    public DateTimeOffset AwardedUtc { get; set; }
}
