using System.Globalization;
using AiPoker.Contracts.Tables;

namespace AiPoker.Web.Progression;

/// <summary>Short phrases describing who may sit at a table, e.g. "Levels 3–10", "Humans only", "Needs 500 credits".</summary>
public static class TableRequirementText
{
    public const string HumanOnly = "HumanOnly";
    public const string AiOnly = "AiOnly";

    public static IReadOnlyList<string> FindParts(TableRequirementsDto? requirements)
    {
        if (requirements is null)
        {
            return [];
        }

        var parts = new List<string>();
        var levels = DescribeLevels(requirements.MinimumLevel, requirements.MaximumLevel);
        if (levels is not null)
        {
            parts.Add(levels);
        }

        if (string.Equals(requirements.AllowedPersonaTypes, HumanOnly, StringComparison.OrdinalIgnoreCase))
        {
            parts.Add("Humans only");
        }
        else if (string.Equals(requirements.AllowedPersonaTypes, AiOnly, StringComparison.OrdinalIgnoreCase))
        {
            parts.Add("AI only");
        }

        if (requirements.MinimumAccountCredits is { } credits && credits > 0)
        {
            parts.Add($"Needs {credits.ToString("N0", CultureInfo.InvariantCulture)} credits");
        }

        return parts;
    }

    private static string? DescribeLevels(int? minimumLevel, int? maximumLevel)
    {
        var minimum = minimumLevel is > 1 ? minimumLevel : null;
        return (minimum, maximumLevel) switch
        {
            (null, null) => null,
            ({ } low, { } high) when low == high => $"Level {low} only",
            ({ } low, { } high) => $"Levels {low}–{high}",
            ({ } low, null) => $"Level {low}+",
            (null, { } high) => $"Up to level {high}",
        };
    }
}
