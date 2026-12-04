using AiPoker.Domain;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Common;

public interface IAppDbContext
{
    DbSet<Account> Accounts { get; }

    DbSet<Persona> Personas { get; }

    DbSet<CreditTransaction> CreditTransactions { get; }

    DbSet<Table> Tables { get; }

    DbSet<Seat> Seats { get; }

    DbSet<TableObserver> TableObservers { get; }

    DbSet<Hand> Hands { get; }

    DbSet<HandAction> HandActions { get; }

    DbSet<HandResult> HandResults { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
