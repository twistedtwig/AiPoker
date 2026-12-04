using AiPoker.Application.Common;
using AiPoker.Domain;
using AiPoker.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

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

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.UseOpenIddict<Guid>();

        builder.Entity<Account>(account =>
        {
            account.Property(existing => existing.Id).ValueGeneratedNever();
            account.Property(existing => existing.DisplayName).HasMaxLength(30).IsRequired();
            account.HasMany(existing => existing.Personas).WithOne().HasForeignKey(persona => persona.AccountId);
        });

        builder.Entity<Persona>(persona =>
        {
            persona.Property(existing => existing.Id).ValueGeneratedNever();
            persona.Property(existing => existing.Name).HasMaxLength(30).IsRequired();
            persona.HasIndex(existing => existing.Name).IsUnique();
            persona.Property(existing => existing.Type).HasConversion<string>().HasMaxLength(10);
            persona.Ignore(existing => existing.ActorType);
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
            result.HasIndex(existing => existing.PersonaId);
            result.HasIndex(existing => new { existing.HandId, existing.PersonaId }).IsUnique();
            result.HasOne<Hand>().WithMany().HasForeignKey(existing => existing.HandId);
        });
    }
}
