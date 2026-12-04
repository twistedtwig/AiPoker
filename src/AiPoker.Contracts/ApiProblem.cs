namespace AiPoker.Contracts;

/// <summary>Standard error body: the AutoValidator ValidationResult shape.</summary>
public sealed record ValidationResponse(bool Success, IReadOnlyDictionary<string, List<string>> Errors);

public static class ApiRoutes
{
    public const string Prefix = "/api/v1";
}
