namespace AiPoker.Contracts.Admin;

public sealed record CreditTransactionDto(Guid TransactionId, string Type, long Amount, long BalanceAfter, Guid? TableId, DateTimeOffset CreatedUtc);
