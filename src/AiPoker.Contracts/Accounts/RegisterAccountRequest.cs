namespace AiPoker.Contracts.Accounts;

public sealed record RegisterAccountRequest(string Email, string DisplayName, string Password);
