using AiPoker.Application.Common;
using AiPoker.Domain;
using AiPoker.Domain.Jobs;
using AiPoker.Domain.Progression;
using AiPoker.Domain.Statistics;
using AiPoker.Games.TexasHoldem.Statistics;
using AiPoker.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace AiPoker.Infrastructure.Persistence;

/// <summary>The game database: identity, OAuth (OpenIddict) data, accounts, tables and hands.</summary>
public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Persona> Personas => Set<Persona>();

    public DbSet<CreditTransaction> CreditTransactions => Set<CreditTransaction>();

    public DbSet<Table> Tables => Set<Table>();

    public DbSet<Seat> Seats => Set<Seat>();

    public DbSet<TableObserver> TableObservers => Set<TableObserver>();

    public DbSet<Hand> Hands => Set<Hand>();

    public DbSet<HandAction> HandActions => Set<HandAction>();

    public DbSet<HandResult> HandResults => Set<HandResult>();

    public DbSet<Area> Areas => Set<Area>();

    public DbSet<TableSession> TableSessions => Set<TableSession>();

    public DbSet<XpAward> XpAwards => Set<XpAward>();

    public DbSet<PersonaXpDaily> PersonaXpDailies => Set<PersonaXpDaily>();

    public DbSet<PersonaBadge> PersonaBadges => Set<PersonaBadge>();

    public DbSet<PersonaGameStatistics> PersonaGameStatistics => Set<PersonaGameStatistics>();

    public DbSet<PersonaPeriodStatistics> PersonaPeriodStatistics => Set<PersonaPeriodStatistics>();

    public DbSet<TexasHoldemHandFact> TexasHoldemHandFacts => Set<TexasHoldemHandFact>();

    public DbSet<TexasHoldemPeriodStatistics> TexasHoldemPeriodStatistics => Set<TexasHoldemPeriodStatistics>();

    public DbSet<BackgroundJob> BackgroundJobs => Set<BackgroundJob>();

    public DbSet<RecurringJob> RecurringJobs => Set<RecurringJob>();

    /// <summary>
    /// Renews persona and account concurrency tokens, so concurrent XP updates or credit movements conflict instead of
    /// overwriting each other.
    /// </summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Persona>().Where(entry => entry.State is EntityState.Modified or EntityState.Added))
        {
            entry.Entity.Version = Guid.NewGuid();
        }

        foreach (var entry in ChangeTracker.Entries<Account>().Where(entry => entry.State is EntityState.Modified or EntityState.Added))
        {
            entry.Entity.Version = Guid.NewGuid();
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// SQLite (used by tests) cannot compare DateTimeOffset or order by decimal in SQL, so those are stored as numbers
    /// there. SQL Server keeps its native types.
    /// </summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<decimal>().HavePrecision(18, 4);
        if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
            configurationBuilder.Properties<decimal>().HaveConversion<double>();
        }
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.UseOpenIddict<Guid>();

        builder.Entity<Account>(account =>
        {
            account.Property(existing => existing.Id).ValueGeneratedNever();
            account.Property(existing => existing.DisplayName).HasMaxLength(30).IsRequired();
            account.HasMany(existing => existing.Personas).WithOne().HasForeignKey(persona => persona.AccountId);
            account.Property(existing => existing.Version).IsConcurrencyToken();
        });

        builder.Entity<Persona>(persona =>
        {
            persona.Property(existing => existing.Id).ValueGeneratedNever();
            persona.Property(existing => existing.Name).HasMaxLength(30).IsRequired();
            persona.HasIndex(existing => existing.Name).IsUnique();
            persona.Property(existing => existing.Type).HasConversion<string>().HasMaxLength(10);
            persona.Ignore(existing => existing.ActorType);
            persona.Property(existing => existing.Version).IsConcurrencyToken();
            persona.HasIndex(existing => new { existing.Level, existing.CurrentXp });
        });

        builder.Entity<CreditTransaction>(transaction =>
        {
            transaction.Property(existing => existing.Id).ValueGeneratedNever();
            transaction.Property(existing => existing.Type).HasConversion<string>().HasMaxLength(20);
            transaction.HasIndex(existing => new { existing.AccountId, existing.CreatedUtc });
            transaction.HasOne<Account>().WithMany().HasForeignKey(existing => existing.AccountId);
        });

        builder.Entity<Table>(table =>
        {
            table.Property(existing => existing.Id).ValueGeneratedNever();
            table.Property(existing => existing.Name).HasMaxLength(50).IsRequired();
            table.HasIndex(existing => existing.Name).IsUnique();
            table.Property(existing => existing.Version).IsConcurrencyToken();
            table.Property(existing => existing.AllowedPersonaTypes).HasConversion<string>().HasMaxLength(20);
            table.HasOne(existing => existing.Area).WithMany().HasForeignKey(existing => existing.AreaId).OnDelete(DeleteBehavior.Restrict);
            table.HasMany(existing => existing.Seats).WithOne().HasForeignKey(seat => seat.TableId);
        });

        builder.Entity<Seat>(seat =>
        {
            seat.Property(existing => existing.Id).ValueGeneratedNever();
            seat.Property(existing => existing.Status).HasConversion<string>().HasMaxLength(20);
            seat.HasIndex(existing => new { existing.TableId, existing.SeatNumber }).IsUnique();
            seat.HasIndex(existing => new { existing.TableId, existing.AccountId }).IsUnique().HasFilter("AccountId IS NOT NULL");
            seat.HasOne(existing => existing.Persona).WithMany().HasForeignKey(existing => existing.PersonaId).OnDelete(DeleteBehavior.Restrict);
            seat.Ignore(existing => existing.IsFree);
        });

        builder.Entity<TableObserver>(observer =>
        {
            observer.Property(existing => existing.Id).ValueGeneratedNever();
            observer.HasIndex(existing => new { existing.TableId, existing.PersonaId }).IsUnique();
            observer.HasOne<Table>().WithMany().HasForeignKey(existing => existing.TableId);
        });

        builder.Entity<Hand>(hand =>
        {
            hand.Property(existing => existing.Id).ValueGeneratedNever();
            hand.Property(existing => existing.Status).HasConversion<string>().HasMaxLength(20);
            hand.HasIndex(existing => new { existing.TableId, existing.HandNumber }).IsUnique();
            hand.HasIndex(existing => existing.Status);
            hand.HasOne<Table>().WithMany().HasForeignKey(existing => existing.TableId);
        });

        builder.Entity<HandAction>(action =>
        {
            action.Property(existing => existing.Id).ValueGeneratedNever();
            action.Property(existing => existing.ActionType).HasMaxLength(20);
            action.Property(existing => existing.ActorType).HasConversion<string>().HasMaxLength(10);
            action.HasIndex(existing => new { existing.HandId, existing.SequenceNumber }).IsUnique();
            action.HasOne<Hand>().WithMany().HasForeignKey(existing => existing.HandId);
        });

        builder.Entity<HandResult>(result =>
        {
            result.Property(existing => existing.Id).ValueGeneratedNever();
            result.HasIndex(existing => new { existing.PersonaId, existing.IsRolledUp });
            result.HasIndex(existing => new { existing.PersonaId, existing.GameTypeId, existing.AreaId, existing.CreatedUtc });
            result.HasIndex(existing => new { existing.HandId, existing.PersonaId }).IsUnique();
            result.HasOne<Hand>().WithMany().HasForeignKey(existing => existing.HandId);
        });

        builder.Entity<Area>(area =>
        {
            area.Property(existing => existing.Id).ValueGeneratedNever();
            area.Property(existing => existing.Name).HasMaxLength(50).IsRequired();
            area.Property(existing => existing.Type).HasConversion<string>().HasMaxLength(20);
        });

        builder.Entity<TableSession>(session =>
        {
            session.Property(existing => existing.Id).ValueGeneratedNever();
            session.HasIndex(existing => new { existing.TableId, existing.PersonaId, existing.EndedUtc });
            session.HasIndex(existing => existing.PersonaId);
            session.Ignore(existing => existing.IsOpen);
        });

        builder.Entity<XpAward>(award =>
        {
            award.Property(existing => existing.Id).ValueGeneratedNever();
            award.Property(existing => existing.Reason).HasConversion<string>().HasMaxLength(20);
            award.HasIndex(existing => new { existing.PersonaId, existing.Reason, existing.SourceId }).IsUnique();
            award.HasIndex(existing => new { existing.PersonaId, existing.AwardedUtc });
        });

        builder.Entity<PersonaXpDaily>(daily =>
        {
            daily.Property(existing => existing.Id).ValueGeneratedNever();
            daily.HasIndex(existing => new { existing.PersonaId, existing.Day }).IsUnique();
        });

        builder.Entity<PersonaBadge>(badge =>
        {
            badge.Property(existing => existing.Id).ValueGeneratedNever();
            badge.HasIndex(existing => new { existing.PersonaId, existing.AwardedUtc });
        });

        builder.Entity<PersonaGameStatistics>(statistics =>
        {
            statistics.ToTable("PersonaGameStatistics", "stats");
            statistics.Property(existing => existing.Id).ValueGeneratedNever();
            statistics.HasIndex(existing => new { existing.PersonaId, existing.GameTypeId, existing.AreaId }).IsUnique();
            statistics.HasIndex(existing => new { existing.GameTypeId, existing.SumNetCredits });
            statistics.HasIndex(existing => new { existing.GameTypeId, existing.LargestPotWon });
        });

        builder.Entity<PersonaPeriodStatistics>(statistics =>
        {
            statistics.ToTable("PersonaPeriodStatistics", "stats");
            statistics.Property(existing => existing.Id).ValueGeneratedNever();
            statistics.Property(existing => existing.PeriodType).HasConversion<string>().HasMaxLength(10);
            statistics.HasIndex(existing => new { existing.PersonaId, existing.GameTypeId, existing.AreaId, existing.PeriodType, existing.PeriodStart }).IsUnique();
            statistics.HasIndex(existing => new { existing.PeriodType, existing.PeriodStart, existing.GameTypeId, existing.SumNetCredits });
            statistics.HasIndex(existing => new { existing.PeriodType, existing.PeriodStart, existing.GameTypeId, existing.LargestPotWon });
        });

        builder.Entity<TexasHoldemHandFact>(fact =>
        {
            fact.ToTable("TexasHoldemHandFacts", "stats");
            fact.Property(existing => existing.Id).ValueGeneratedNever();
            fact.HasIndex(existing => new { existing.HandId, existing.PersonaId }).IsUnique();
            fact.HasIndex(existing => new { existing.PersonaId, existing.IsRolledUp });
            fact.HasIndex(existing => new { existing.PersonaId, existing.GameTypeId, existing.AreaId, existing.Day });
        });

        builder.Entity<TexasHoldemPeriodStatistics>(statistics =>
        {
            statistics.ToTable("TexasHoldemPeriodStatistics", "stats");
            statistics.Property(existing => existing.Id).ValueGeneratedNever();
            statistics.Property(existing => existing.PeriodType).HasConversion<string>().HasMaxLength(10);
            statistics.HasIndex(existing => new { existing.PersonaId, existing.GameTypeId, existing.AreaId, existing.PeriodType, existing.PeriodStart }).IsUnique();
        });

        builder.Entity<BackgroundJob>(job =>
        {
            job.ToTable("BackgroundJobs", "jobs");
            job.Property(existing => existing.Id).ValueGeneratedNever();
            job.Property(existing => existing.JobType).HasMaxLength(100).IsRequired();
            job.Property(existing => existing.ParameterKey).HasMaxLength(100).IsRequired();
            job.Property(existing => existing.DeduplicationKey).HasMaxLength(210);
            job.Property(existing => existing.LockedBy).HasMaxLength(200);
            job.Property(existing => existing.Error).HasMaxLength(BackgroundJob.MaximumErrorLength);
            job.Property(existing => existing.Kind).HasConversion<string>().HasMaxLength(20);
            job.Property(existing => existing.Status).HasConversion<string>().HasMaxLength(20);
            job.Property(existing => existing.Version).IsConcurrencyToken();
            job.HasIndex(existing => existing.DeduplicationKey).IsUnique().HasFilter("DeduplicationKey IS NOT NULL");
            job.HasIndex(existing => new { existing.Status, existing.RunAtUtc });
            job.HasIndex(existing => new { existing.Status, existing.CompletedUtc });
            job.HasIndex(existing => existing.CreatedUtc);
        });

        builder.Entity<RecurringJob>(recurring =>
        {
            recurring.ToTable("RecurringJobs", "jobs");
            recurring.Property(existing => existing.Id).ValueGeneratedNever();
            recurring.Property(existing => existing.Name).HasMaxLength(100).IsRequired();
            recurring.Property(existing => existing.JobType).HasMaxLength(100).IsRequired();
            recurring.Property(existing => existing.CronExpression).HasMaxLength(100).IsRequired();
            recurring.Property(existing => existing.Version).IsConcurrencyToken();
            recurring.HasIndex(existing => existing.Name).IsUnique();
        });
    }
}
