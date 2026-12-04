using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AiPoker.Infrastructure.Persistence;

/// <summary>Used by `dotnet ef` to create migrations without starting the API.</summary>
public sealed class DesignTimeAppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=localhost,1433;Database=AiPokerGame;User Id=sa;Password=design-time-only;TrustServerCertificate=True")
            .Options;
        return new AppDbContext(options);
    }
}
