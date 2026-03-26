using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PMS.Api.Tests.TestFixtures;
using PMS.Application.Departments.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace PMS.Api.Tests.Controllers;

public class DepartmentsControllerTests : IClassFixture<ApiTestFixture>
{
    private readonly ApiTestFixture _fixture;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public DepartmentsControllerTests(ApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// DEP4: Employee role sees only own department in list.
    /// </summary>
    [Fact]
    public async Task Employee_sees_only_own_department()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        await db.Database.EnsureCreatedAsync();

        var dept1 = new Department { Name = "Engineering-DEP4" };
        var dept2 = new Department { Name = "Marketing-DEP4" };
        db.Departments.AddRange(dept1, dept2);
        await db.SaveChangesAsync();

        var emp = new Employee
        {
            FirstName = "DEP4", LastName = "Employee",
            Email = "dep4.emp@co.za", Role = Role.Employee,
            DepartmentId = dept1.Id
        };
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        var client = _fixture.CreateAuthenticatedClient(emp.Id, Role.Employee);
        var response = await client.GetAsync("/api/v1/departments");
        response.EnsureSuccessStatusCode();

        var depts = await response.Content.ReadFromJsonAsync<List<DepartmentDto>>(JsonOptions);
        Assert.NotNull(depts);
        Assert.Single(depts);
        Assert.Equal(dept1.Id, depts[0].Id);
    }

    /// <summary>
    /// DEP5: Manager sees own + reports' departments.
    /// </summary>
    [Fact]
    public async Task Manager_sees_own_and_reports_departments()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        await db.Database.EnsureCreatedAsync();

        var deptA = new Department { Name = "Sales-DEP5" };
        var deptB = new Department { Name = "Support-DEP5" };
        var deptC = new Department { Name = "Finance-DEP5" };
        db.Departments.AddRange(deptA, deptB, deptC);
        await db.SaveChangesAsync();

        var manager = new Employee
        {
            FirstName = "DEP5", LastName = "Manager",
            Email = "dep5.mgr@co.za", Role = Role.Manager,
            DepartmentId = deptA.Id
        };
        db.Employees.Add(manager);
        await db.SaveChangesAsync();

        var report = new Employee
        {
            FirstName = "DEP5", LastName = "Report",
            Email = "dep5.rpt@co.za", Role = Role.Employee,
            DepartmentId = deptB.Id, ManagerId = manager.Id
        };
        db.Employees.Add(report);
        await db.SaveChangesAsync();

        var client = _fixture.CreateAuthenticatedClient(manager.Id, Role.Manager);
        var response = await client.GetAsync("/api/v1/departments");
        response.EnsureSuccessStatusCode();

        var depts = await response.Content.ReadFromJsonAsync<List<DepartmentDto>>(JsonOptions);
        Assert.NotNull(depts);

        var deptIds = depts.Select(d => d.Id).ToHashSet();
        Assert.Contains(deptA.Id, deptIds);
        Assert.Contains(deptB.Id, deptIds);
        Assert.DoesNotContain(deptC.Id, deptIds);
    }

    /// <summary>
    /// DEP6: DeptHead sees own department subtree.
    /// </summary>
    [Fact]
    public async Task DeptHead_sees_own_department_subtree()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        await db.Database.EnsureCreatedAsync();

        var parentDept = new Department { Name = "Operations-DEP6" };
        db.Departments.Add(parentDept);
        await db.SaveChangesAsync();

        var childDept = new Department { Name = "Logistics-DEP6", ParentDepartmentId = parentDept.Id };
        var unrelatedDept = new Department { Name = "Legal-DEP6" };
        db.Departments.AddRange(childDept, unrelatedDept);
        await db.SaveChangesAsync();

        var deptHead = new Employee
        {
            FirstName = "DEP6", LastName = "Head",
            Email = "dep6.head@co.za", Role = Role.DepartmentHead,
            DepartmentId = parentDept.Id
        };
        db.Employees.Add(deptHead);
        await db.SaveChangesAsync();

        var client = _fixture.CreateAuthenticatedClient(deptHead.Id, Role.DepartmentHead);
        var response = await client.GetAsync("/api/v1/departments");
        response.EnsureSuccessStatusCode();

        var depts = await response.Content.ReadFromJsonAsync<List<DepartmentDto>>(JsonOptions);
        Assert.NotNull(depts);

        var deptIds = depts.Select(d => d.Id).ToHashSet();
        Assert.Contains(parentDept.Id, deptIds);
        Assert.Contains(childDept.Id, deptIds);
        Assert.DoesNotContain(unrelatedDept.Id, deptIds);
    }

    /// <summary>
    /// DEP7: HRAdmin/Executive sees all departments.
    /// </summary>
    [Fact]
    public async Task HRAdmin_sees_all_departments()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        await db.Database.EnsureCreatedAsync();

        var dept1 = new Department { Name = "HR-DEP7" };
        var dept2 = new Department { Name = "IT-DEP7" };
        db.Departments.AddRange(dept1, dept2);
        await db.SaveChangesAsync();

        var admin = new Employee
        {
            FirstName = "DEP7", LastName = "Admin",
            Email = "dep7.admin@co.za", Role = Role.HRAdmin,
            DepartmentId = dept1.Id
        };
        db.Employees.Add(admin);
        await db.SaveChangesAsync();

        var client = _fixture.CreateAuthenticatedClient(admin.Id, Role.HRAdmin);
        var response = await client.GetAsync("/api/v1/departments");
        response.EnsureSuccessStatusCode();

        var depts = await response.Content.ReadFromJsonAsync<List<DepartmentDto>>(JsonOptions);
        Assert.NotNull(depts);

        var deptIds = depts.Select(d => d.Id).ToHashSet();
        Assert.Contains(dept1.Id, deptIds);
        Assert.Contains(dept2.Id, deptIds);
    }

    /// <summary>
    /// PERF1: Employee search queries database directly (functional verification).
    /// Verifies that search filtering works correctly through the API.
    /// </summary>
    [Fact]
    public async Task Employee_search_returns_filtered_results()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        await db.Database.EnsureCreatedAsync();

        var emp1 = new Employee
        {
            FirstName = "Zara", LastName = "Searchable",
            Email = "zara.search@co.za", Role = Role.HRAdmin
        };
        var emp2 = new Employee
        {
            FirstName = "Xander", LastName = "Hidden",
            Email = "xander.hidden@co.za", Role = Role.Employee
        };
        db.Employees.AddRange(emp1, emp2);
        await db.SaveChangesAsync();

        var client = _fixture.CreateAuthenticatedClient(emp1.Id, Role.HRAdmin);

        // Search by first name
        var response = await client.GetAsync("/api/v1/employees?search=Zara");
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        var employees = JsonSerializer.Deserialize<List<JsonElement>>(json, JsonOptions);
        Assert.NotNull(employees);
        Assert.All(employees, e =>
        {
            var name = e.GetProperty("firstName").GetString();
            Assert.Equal("Zara", name);
        });

        // Search by email
        var response2 = await client.GetAsync("/api/v1/employees?search=xander.hidden");
        response2.EnsureSuccessStatusCode();

        var json2 = await response2.Content.ReadAsStringAsync();
        var employees2 = JsonSerializer.Deserialize<List<JsonElement>>(json2, JsonOptions);
        Assert.NotNull(employees2);
        Assert.Contains(employees2, e => e.GetProperty("email").GetString() == "xander.hidden@co.za");
    }
}
