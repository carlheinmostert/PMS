using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PMS.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by EF Core tooling (dotnet ef migrations) when no startup project
/// is configured with a DbContext registration.
/// </summary>
public class PmsDbContextFactory : IDesignTimeDbContextFactory<PmsDbContext>
{
    public PmsDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<PmsDbContext>();
        optionsBuilder.UseNpgsql(
            "Host=localhost;Port=5432;Database=pms_dev;Username=postgres;Password=postgres");

        return new PmsDbContext(optionsBuilder.Options);
    }
}
