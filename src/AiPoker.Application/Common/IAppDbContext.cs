using AiPoker.Domain;
using AiPoker.Domain.Jobs;
using AiPoker.Domain.Progression;
using AiPoker.Domain.Statistics;
using AiPoker.Games.TexasHoldem.Statistics;
using Microsoft.EntityFrameworkCore;

namespace AiPoker.Application.Common;

public interface IAppDbContext
{
    DbSet<Account> Accounts { get; }

    DbSet<Persona> Personas { get; }

    DbSet<CreditTransaction> CreditTransactions { get; }

    DbSet<Area> Areas { get; }

    DbSet<Table> Tables { get; }

    DbSet<Seat> Seats { get; }

    DbSet<TableObserver> TableObservers { get; }

    DbSet<TableSession> TableSessions { get; }

    DbSet<Hand> Hands { get; }

    DbSet<HandAction> HandActions { get; }

    DbSet<HandResult> HandResults { get; }

    DbSet<XpAward> XpAwards { get; }

    DbSet<PersonaXpDaily> PersonaXpDailies { get; }

    DbSet<PersonaBadge> PersonaBadges { get; }

    DbSet<PersonaGameStatistics> PersonaGameStatistics { get; }

    DbSet<PersonaPeriodStatistics> PersonaPeriodStatistics { get; }

    DbSet<TexasHoldemHandFact> TexasHoldemHandFacts { get; }

    DbSet<TexasHoldemPeriodStatistics> TexasHoldemPeriodStatistics { get; }

    DbSet<BackgroundJob> BackgroundJobs { get; }

    DbSet<RecurringJob> RecurringJobs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
