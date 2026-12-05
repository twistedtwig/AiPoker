using System.Globalization;

namespace AiPoker.Web.Progression;

public static class StatisticFormat
{
    public const string Missing = "–";

    public static string Format(decimal? value, bool isPercent)
    {
        if (value is not { } number)
        {
            return Missing;
        }

        return isPercent
            ? number.ToString("0.#", CultureInfo.InvariantCulture) + "%"
            : number.ToString("#,0.##", CultureInfo.InvariantCulture);
    }

    public static string FormatDate(DateTimeOffset value)
    {
        return value.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static string FormatDateTime(DateTimeOffset? value)
    {
        return value is { } moment ? moment.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : Missing;
    }
}
