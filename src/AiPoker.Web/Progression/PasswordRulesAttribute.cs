using System.ComponentModel.DataAnnotations;
using AiPoker.Contracts.Accounts;

namespace AiPoker.Web.Progression;

/// <summary>Validates a password against <see cref="PasswordRules"/>; empty values are left to <see cref="RequiredAttribute"/>.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class PasswordRulesAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var password = value as string;
        if (string.IsNullOrEmpty(password))
        {
            return ValidationResult.Success;
        }

        var problems = PasswordRules.FindProblems(password);
        if (problems.Count == 0)
        {
            return ValidationResult.Success;
        }

        var memberNames = validationContext.MemberName is null ? null : new[] { validationContext.MemberName };
        return new ValidationResult(string.Join(" ", problems), memberNames);
    }
}
