using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PMS.Api.Tests.TestFixtures;
using PMS.Application.Organogram;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace PMS.Api.Tests.Controllers;

public class OrganogramControllerTests : IClassFixture<ApiTestFixture>
{
    private readonly ApiTestFixture _fixture;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public OrganogramControllerTests(ApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// [O32] DeptHead organogram scoped to own department subtree
    /// </summary>
    [Fact]
    public async Task O32_DeptHead_organogram_scoped_to_department_subtree()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        await db.Database.EnsureCreatedAsync();

        // Create departments: Engineering (parent) -> QA (child), and unrelated Finance
        var engineering = new Department { Name = "Engineering-O32" };
        var finance = new Department { Name = "Finance-O32" };
        db.Departments.AddRange(engineering, finance);
        await db.SaveChangesAsync();

        var qa = new Department { Name = "QA-O32", ParentDepartmentId = engineering.Id };
        db.Departments.Add(qa);
        await db.SaveChangesAsync();

        // Create employees
        var deptHead = new Employee
        {
            FirstName = "O32", LastName = "DeptHead",
            Email = "o32.depthead@co.za", Role = Role.DepartmentHead,
            DepartmentId = engineering.Id, Status = EmployeeStatus.Active
        };
        var engEmployee = new Employee
        {
            FirstName = "O32", LastName = "Engineer",
            Email = "o32.eng@co.za", Role = Role.Employee,
            DepartmentId = engineering.Id, Status = EmployeeStatus.Active
        };
        var qaEmployee = new Employee
        {
            FirstName = "O32", LastName = "QATester",
            Email = "o32.qa@co.za", Role = Role.Employee,
            DepartmentId = qa.Id, Status = EmployeeStatus.Active
        };
        var finEmployee = new Employee
        {
            FirstName = "O32", LastName = "Accountant",
            Email = "o32.fin@co.za", Role = Role.Employee,
            DepartmentId = finance.Id, Status = EmployeeStatus.Active
        };
        db.Employees.AddRange(deptHead, engEmployee, qaEmployee, finEmployee);
        await db.SaveChangesAsync();

        var client = _fixture.CreateAuthenticatedClient(deptHead.Id, Role.DepartmentHead);
        var response = await client.GetAsync("/api/v1/organogram");
        response.EnsureSuccessStatusCode();

        var nodes = await response.Content.ReadFromJsonAsync<List<OrganogramNodeDto>>(JsonOptions);
        Assert.NotNull(nodes);

        // Department nodes should include Engineering and QA (subtree) but NOT Finance
        var deptNodes = nodes.Where(n => n.NodeType == "department").ToList();
        Assert.Contains(deptNodes, n => n.Name == "Engineering-O32");
        Assert.Contains(deptNodes, n => n.Name == "QA-O32");
        Assert.DoesNotContain(deptNodes, n => n.Name == "Finance-O32");

        // Employee nodes should include engineering + QA employees but NOT finance employee
        var empNodes = nodes.Where(n => n.NodeType == "employee").ToList();
        var empNames = empNodes.Select(n => n.Name).ToHashSet();
        Assert.Contains("O32 DeptHead", empNames);
        Assert.Contains("O32 Engineer", empNames);
        Assert.Contains("O32 QATester", empNames);
        Assert.DoesNotContain("O32 Accountant", empNames);
    }
}
