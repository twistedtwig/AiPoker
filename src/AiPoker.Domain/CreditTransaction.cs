namespace AiPoker.Domain;

public enum CreditTransactionType
{
    Registration = 0,
    Refresh = 1,
    TableBuyIn = 2,
    TableCashOut = 3,
}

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
