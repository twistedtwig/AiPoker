namespace AiPoker.Web.Api;

/// <summary>Filters for <c>GET /api/v1/rankings</c>. Null values are left out so the API applies its defaults.</summary>
public sealed record RankingQuery(
    string? Metric = null,
    string? Period = null,
    Guid? GameTypeId = null,
    Guid? AreaId = null,
    int? MinimumLevel = null,
    int? MaximumLevel = null,
    int? MinimumHands = null,
    DateOnly? Date = null,
    int? Count = null);
