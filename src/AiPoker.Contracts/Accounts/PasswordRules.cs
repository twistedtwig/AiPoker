namespace AiPoker.Contracts.Accounts;

/// <summary>
/// The password policy, shared by the API's validation and the website's forms. ASP.NET Identity is configured with the
/// same rules; like Identity, only the ASCII letters A-Z and a-z count as upper and lower case letters, and 0-9 as digits.
/// Other characters are allowed but not required.
/// </summary>
public static class PasswordRules
{
    public const int MinimumLength = 8;

    public const string Description = "At least 8 characters, with an upper case letter (A-Z), a lower case letter (a-z) and a digit. Other characters are allowed.";

    public static IReadOnlyList<string> FindProblems(string? password)
    {
        var value = password ?? string.Empty;
        var problems = new List<string>();
        if (value.Length < MinimumLength)
        {
            problems.Add($"The password must be at least {MinimumLength} characters.");
        }

        if (!value.Any(char.IsAsciiLetterUpper))
        {
            problems.Add("The password must contain an upper case letter (A-Z).");
        }

        if (!value.Any(char.IsAsciiLetterLower))
        {
            problems.Add("The password must contain a lower case letter (a-z).");
        }

        if (!value.Any(char.IsAsciiDigit))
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
