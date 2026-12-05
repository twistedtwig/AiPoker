using System.Globalization;
using System.Text;

namespace AiPoker.Web.Api;

/// <summary>Builds the relative API paths that carry query strings. Empty values are omitted.</summary>
public static class ApiPaths
{
    public const string Prefix = "api/v1";

    public static string Rankings(RankingQuery query)
    {
        return Build(
            $"{Prefix}/rankings",
            ("metric", query.Metric),
            ("period", query.Period),
            ("gameTypeId", query.GameTypeId?.ToString()),
            ("areaId", query.AreaId?.ToString()),
            ("minimumLevel", Format(query.MinimumLevel)),
            ("maximumLevel", Format(query.MaximumLevel)),
            ("minimumHands", Format(query.MinimumHands)),
            ("date", query.Date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            ("count", Format(query.Count)));
    }

    public static string AdminAccounts(string? search, int page, int pageSize)
    {
        return Build(
            $"{Prefix}/admin/accounts",
            ("search", search?.Trim()),
            ("page", Format(page)),
            ("pageSize", Format(pageSize)));
    }

    public static string AdminJobs(string? status, string? jobType, int page, int pageSize)
    {
        return Build(
            $"{Prefix}/admin/jobs",
            ("status", status),
            ("jobType", jobType?.Trim()),
            ("page", Format(page)),
            ("pageSize", Format(pageSize)));
    }

    public static string Build(string path, params (string Name, string? Value)[] parameters)
    {
        var builder = new StringBuilder(path);
        var separator = '?';
        foreach (var (name, value) in parameters)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            builder.Append(separator).Append(Uri.EscapeDataString(name)).Append('=').Append(Uri.EscapeDataString(value));
            separator = '&';
        }

        return builder.ToString();
    }

    private static string? Format(int? value)
    {
        return value?.ToString(CultureInfo.InvariantCulture);
    }
}
