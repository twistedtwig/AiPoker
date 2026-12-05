namespace AiPoker.Application.Common;

/// <summary>
/// At least 8 characters with an upper case letter, a lower case letter and a digit. Other characters are allowed but
/// not required. ASP.NET Identity is configured with the same rules; this copy gives field-level API errors.
/// </summary>
public static class PasswordRules
{
    public const int MinimumLength = 8;

    public const string Description = "Passwords need at least 8 characters, including an upper case letter, a lower case letter and a number.";

    public static bool IsStrong(string? password)
    {
        return password is not null
            && password.Length >= MinimumLength
            && password.Any(char.IsUpper)
            && password.Any(char.IsLower)
            && password.Any(char.IsDigit);
    }
}
