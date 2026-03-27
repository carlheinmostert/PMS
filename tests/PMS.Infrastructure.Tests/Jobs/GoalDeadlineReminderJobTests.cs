using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Jobs;
using PMS.Infrastructure.Persistence;

namespace PMS.Infrastructure.Tests.Jobs;

public class GoalDeadlineReminderJobTests : IDisposable
{
    private readonly PmsDbContext _db;

    public GoalDeadlineReminderJobTests()
    {
        var options = new DbContextOptionsBuilder<PmsDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _db = new PmsDbContext(options);
    }

    public void Dispose() => _db.Dispose();

    /// <summary>
    /// [NT1] Creates reminder for goals due in 7 days
    /// </summary>
    [Fact]
    public async Task NT1_Creates_reminder_for_goals_due_in_7_days()
    {
        var employee = new Employee { FirstName = "Test", LastName = "User", Email = "test@test.com" };
        _db.Set<Employee>().Add(employee);
        var goal = new Goal
        {
            Title = "Q1 Target",
            EmployeeId = employee.Id,
            Status = GoalStatus.Active,
            DueDate = DateTime.UtcNow.AddDays(5)
        };
        _db.Set<Goal>().Add(goal);
        await _db.SaveChangesAsync();

        var job = new GoalDeadlineReminderJob(_db, NullLogger<GoalDeadlineReminderJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);

        var notifications = await _db.Notifications.Where(n => n.RecipientEmployeeId == employee.Id).ToListAsync();
        Assert.Single(notifications);
        Assert.Contains("Q1 Target", notifications[0].Subject);
    }

    /// <summary>
    /// [NT1] Does not create duplicate reminders
    /// </summary>
    [Fact]
    public async Task NT1_Does_not_create_duplicate_reminders()
    {
        var employee = new Employee { FirstName = "Test", LastName = "User2", Email = "test2@test.com" };
        _db.Set<Employee>().Add(employee);
        var goal = new Goal
        {
            Title = "Q1 Target 2",
            EmployeeId = employee.Id,
            Status = GoalStatus.Active,
            DueDate = DateTime.UtcNow.AddDays(3)
        };
        _db.Set<Goal>().Add(goal);
        await _db.SaveChangesAsync();

        var job = new GoalDeadlineReminderJob(_db, NullLogger<GoalDeadlineReminderJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);
        await job.ExecuteAsync(CancellationToken.None); // Run twice

        var notifications = await _db.Notifications.Where(n => n.RecipientEmployeeId == employee.Id).ToListAsync();
        Assert.Single(notifications); // Only one reminder, not two
    }

    /// <summary>
    /// [NT1] Does not create reminder for goals due beyond 7 days
    /// </summary>
    [Fact]
    public async Task NT1_Does_not_create_reminder_for_goals_due_beyond_7_days()
    {
        var employee = new Employee { FirstName = "Test", LastName = "User3", Email = "test3@test.com" };
        _db.Set<Employee>().Add(employee);
        var goal = new Goal
        {
            Title = "Far Away Goal",
            EmployeeId = employee.Id,
            Status = GoalStatus.Active,
            DueDate = DateTime.UtcNow.AddDays(15)
        };
        _db.Set<Goal>().Add(goal);
        await _db.SaveChangesAsync();

        var job = new GoalDeadlineReminderJob(_db, NullLogger<GoalDeadlineReminderJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);

        var notifications = await _db.Notifications.Where(n => n.RecipientEmployeeId == employee.Id).ToListAsync();
        Assert.Empty(notifications);
    }
}
