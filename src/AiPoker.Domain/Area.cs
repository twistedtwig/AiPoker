namespace AiPoker.Domain;

public enum AreaType
{
    Public = 0,
    PrivateGroup = 1,
    League = 2,
    Tournament = 3,
    Practice = 4,
}

/// <summary>
/// Where tables live. Everything played, every statistic and every ranking belongs to an area, so private groups,
/// leagues, tournaments and practice zones can be added later without reshaping the data. Only Public exists today.
/// </summary>
public class Area
{
    public static readonly Guid PublicAreaId = Guid.Parse("2d8f6c1a-7b3e-4c59-9a10-5e4b7c3d0001");

    public Guid Id { get; set; }

    public AreaType Type { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Only hands played in areas that earn XP award XP and count towards rankings.</summary>
    public bool EarnsXp { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedUtc { get; set; }
}
