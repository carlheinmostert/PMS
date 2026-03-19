using PMS.Domain.Entities;
using PMS.Domain.Enums;

namespace PMS.Infrastructure.Persistence;

public static class SeedData
{
    public static async Task SeedAsync(PmsDbContext context)
    {
        if (context.Employees.Any()) return;

        // Departments
        var engineering = new Department { Name = "Engineering" };
        var operations = new Department { Name = "Operations" };
        var hr = new Department { Name = "Human Resources" };

        // Save departments first (without heads to avoid circular dependency)
        context.Departments.AddRange(engineering, operations, hr);
        await context.SaveChangesAsync();

        // Employees
        var sarah = new Employee
        {
            FirstName = "Sarah", LastName = "Mokoena", Email = "sarah.mokoena@company.co.za",
            Title = "HR Director", Role = Role.Employee | Role.HRAdmin | Role.Executive,
            Department = hr, JobLevel = "8"
        };

        var thabo = new Employee
        {
            FirstName = "Thabo", LastName = "Molefe", Email = "thabo.molefe@company.co.za",
            Title = "Engineering Manager", Role = Role.Employee | Role.Manager | Role.DepartmentHead,
            Department = engineering, JobLevel = "7"
        };

        var nomsa = new Employee
        {
            FirstName = "Nomsa", LastName = "Dlamini", Email = "nomsa.dlamini@company.co.za",
            Title = "Operations Manager", Role = Role.Employee | Role.Manager | Role.DepartmentHead,
            Department = operations, JobLevel = "7"
        };

        var sipho = new Employee
        {
            FirstName = "Sipho", LastName = "Ndlovu", Email = "sipho.ndlovu@company.co.za",
            Title = "Senior Developer", Role = Role.Employee,
            Department = engineering, Manager = thabo, JobLevel = "5"
        };

        var lerato = new Employee
        {
            FirstName = "Lerato", LastName = "Khumalo", Email = "lerato.khumalo@company.co.za",
            Title = "Developer", Role = Role.Employee,
            Department = engineering, Manager = thabo, JobLevel = "4"
        };

        var bongani = new Employee
        {
            FirstName = "Bongani", LastName = "Zulu", Email = "bongani.zulu@company.co.za",
            Title = "Site Foreman", Role = Role.Employee | Role.Manager,
            Department = operations, Manager = nomsa, JobLevel = "4",
            PreferredChannel = PreferredChannel.WhatsApp
        };

        context.Employees.AddRange(sarah, thabo, nomsa, sipho, lerato, bongani);
        await context.SaveChangesAsync();

        // Now set department heads (circular ref resolved by saving in two passes)
        engineering.Head = thabo;
        operations.Head = nomsa;
        await context.SaveChangesAsync();

        // Sample goals
        var goal1 = new Goal
        {
            Title = "Ship PMS Phase 1", Status = GoalStatus.Active,
            Type = GoalType.Team, Employee = thabo, DueDate = DateTime.Parse("2026-04-03").ToUniversalTime(),
            KeyResults =
            {
                new KeyResult { Title = "Foundation complete", TargetValue = 100, CurrentValue = 0 },
                new KeyResult { Title = "Goals module live", TargetValue = 100, CurrentValue = 0 }
            }
        };

        var goal2 = new Goal
        {
            Title = "Complete .NET certification", Status = GoalStatus.Active,
            Employee = sipho, DueDate = DateTime.Parse("2026-06-30").ToUniversalTime(),
            ManualProgress = 25
        };

        context.Goals.AddRange(goal1, goal2);
        await context.SaveChangesAsync();
    }
}
