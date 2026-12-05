namespace AiPoker.Contracts.Accounts;

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
