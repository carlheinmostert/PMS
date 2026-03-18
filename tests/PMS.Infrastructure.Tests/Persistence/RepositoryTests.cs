using Microsoft.EntityFrameworkCore;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
using PMS.Infrastructure.Persistence.Repositories;
using Testcontainers.PostgreSql;

namespace PMS.Infrastructure.Tests.Persistence;

public class RepositoryTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    private PmsDbContext _dbContext = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        var options = new DbContextOptionsBuilder<PmsDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;
        _dbContext = new PmsDbContext(options);
        await _dbContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _dbContext.DisposeAsync();
        await _postgres.DisposeAsync();
    }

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

    [Fact]
    public async Task Soft_deleted_entities_are_filtered_by_default()
    {
        var repo = new Repository<Employee>(_dbContext);
        var emp = new Employee { FirstName = "Del", LastName = "Eted", Email = "del@test.com" };
        await repo.AddAsync(emp);
        emp.SoftDelete();
        await repo.UpdateAsync(emp);

        var result = await repo.GetByIdAsync(emp.Id);

        Assert.Null(result);
    }
}
