using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NerdLandia.Infrastructure.Persistence;

/// <summary>Used by <c>dotnet ef</c> only; no database connection is opened to add migrations.</summary>
[ExcludeFromCodeCoverage(Justification = "Design-time only (dotnet ef).")]
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Host=localhost;Port=5432;Database=nerdlandia;Username=nerdlandia;Password=nerdlandia";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(PostgresConnectionString.Normalize(connectionString))
            .Options;
        return new AppDbContext(options);
    }
}
