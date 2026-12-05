namespace AiPoker.Domain;

public class CreditTransaction
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public long Amount { get; set; }

    public CreditTransactionType Type { get; set; }

    public Guid? TableId { get; set; }

    public long BalanceAfter { get; set; }

    public DateTimeOffset CreatedUtc { get; set; }
}
