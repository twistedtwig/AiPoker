namespace AiPoker.Web.Progression;

/// <summary>The API's password policy, checked in the browser before the request is sent.</summary>
public static class PasswordRules
{
    public const int MinimumLength = 8;

    public const string Hint = "At least 8 characters, with an upper case letter, a lower case letter and a digit. Other characters are allowed.";

    public static IReadOnlyList<string> FindProblems(string? password)
    {
        var value = password ?? string.Empty;
        var problems = new List<string>();
        if (value.Length < MinimumLength)
        {
            problems.Add($"The password must be at least {MinimumLength} characters.");
        }

        if (!value.Any(char.IsUpper))
        {
            problems.Add("The password must contain an upper case letter.");
        }

        if (!value.Any(char.IsLower))
        {
            problems.Add("The password must contain a lower case letter.");
        }

        if (!value.Any(char.IsDigit))
        {
            problems.Add("The password must contain a digit.");
        }

        return problems;
    }

    public static bool IsValid(string? password)
    {
        return FindProblems(password).Count == 0;
    }
}
