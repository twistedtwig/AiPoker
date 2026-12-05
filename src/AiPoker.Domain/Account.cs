namespace AiPoker.Domain;

/// <summary>A registered person. Shares its id with the identity user. Credits belong to the account, not a persona.</summary>
public class Account
{
    public const long RegistrationCredits = 2000;

    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public long CurrentCredits { get; set; }

    public long TotalCreditsObtained { get; set; }

    public DateTimeOffset CreatedUtc { get; set; }

    /// <summary>A disabled account cannot sign in, get tokens or play.</summary>
    public bool IsDisabled { get; set; }

    public DateTimeOffset? DisabledUtc { get; set; }

    /// <summary>
    /// Concurrency token, renewed on every save. The account's personas can play at several tables at once and each
    /// table has its own lock, so two buy-ins or cash-outs could otherwise both start from the same balance.
    /// </summary>
    public Guid Version { get; set; }

    public List<Persona> Personas { get; set; } = [];

    public CreditTransaction GrantCredits(Guid transactionId, long amount, CreditTransactionType type, DateTimeOffset now)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Granted credits must be positive.");
        }

        CurrentCredits += amount;
        TotalCreditsObtained += amount;
        return CreateTransaction(transactionId, amount, type, null, now);
    }

    public CreditTransaction MoveCreditsToTable(Guid transactionId, long amount, Guid tableId, DateTimeOffset now)
    {
        if (amount <= 0 || amount > CurrentCredits)
        {
            throw new InvalidOperationException("Not enough credits.");
        }

        CurrentCredits -= amount;
        return CreateTransaction(transactionId, -amount, CreditTransactionType.TableBuyIn, tableId, now);
    }

    /// <summary>Chips returning from a table are not newly obtained credits, so the lifetime total is unchanged.</summary>
    public CreditTransaction ReturnCreditsFromTable(Guid transactionId, long amount, Guid tableId, DateTimeOffset now)
    {
        CurrentCredits += amount;
        return CreateTransaction(transactionId, amount, CreditTransactionType.TableCashOut, tableId, now);
    }

    private CreditTransaction CreateTransaction(Guid transactionId, long amount, CreditTransactionType type, Guid? tableId, DateTimeOffset now)
    {
        return new CreditTransaction
        {
            Id = transactionId,
            AccountId = Id,
            Amount = amount,
            Type = type,
            TableId = tableId,
            BalanceAfter = CurrentCredits,
            CreatedUtc = now,
        };
    }
}
