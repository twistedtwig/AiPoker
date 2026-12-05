namespace AiPoker.Contracts;

/// <summary>Standard error body: the AutoValidator ValidationResult shape.</summary>
public sealed record ValidationResponse(bool Success, IReadOnlyDictionary<string, List<string>> Errors);
