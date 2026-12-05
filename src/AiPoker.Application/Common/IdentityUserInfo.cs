namespace AiPoker.Application.Common;

public sealed record IdentityUserInfo(Guid AccountId, string Email, bool IsSystemAdmin, bool IsLockedOut);
