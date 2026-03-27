using Microsoft.EntityFrameworkCore;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
using PMS.Infrastructure.Persistence.Repositories;

namespace PMS.Infrastructure.Tests.Persistence;

public class RepositoryTests : IDisposable
{
    private readonly PmsDbContext _dbContext;

    public RepositoryTests()
    {
        var options = new DbContextOptionsBuilder<PmsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _dbContext = new PmsDbContext(options);
    }

    public void Dispose() => _dbContext.Dispose();

    /// <summary>
    /// [INTERNAL] Repository AddAsync persists and retrieves entity
    /// </summary>
    [Fact]
    public async Task AddAsync_persists_entity()
    {
        var repo = new Repository<Employee>(_dbContext);
        var emp = new Employee { FirstName = "Sipho", LastName = "Ndlovu", Email = "sipho@test.com" };

        var result = await repo.AddAsync(emp);
        var found = await repo.GetByIdAsync(result.Id);

        Assert.NotNull(found);
        Assert.Equal("Sipho", found.FirstName);
    }

    /// <summary>
    /// [INTERNAL] Repository FindAsync predicate filtering works
    /// </summary>
    [Fact]
    public async Task FindAsync_filters_correctly()
    {
        var repo = new Repository<Employee>(_dbContext);
        await repo.AddAsync(new Employee { FirstName = "A", LastName = "B", Email = "a@b.com", Role = Role.Manager | Role.Employee });
        await repo.AddAsync(new Employee { FirstName = "C", LastName = "D", Email = "c@d.com", Role = Role.Employee });

        var managers = await repo.FindAsync(e => e.Role.HasFlag(Role.Manager));

        Assert.Single(managers);
        Assert.Equal("A", managers[0].FirstName);
    }

    /// <summary>
    /// [INTERNAL] Global query filter excludes soft-deleted entities
    /// </summary>
    [Fact]
    public async Task Soft_deleted_entities_are_filtered_by_default()
    {
        var repo = new Repository<Employee>(_dbContext);
        var emp = new Employee { FirstName = "Del", LastName = "Eted", Email = "del@test.com" };
        await repo.AddAsync(emp);
        await repo.DeleteAsync(emp);

        var result = await repo.GetByIdAsync(emp.Id);

        Assert.Null(result);
    }
}
