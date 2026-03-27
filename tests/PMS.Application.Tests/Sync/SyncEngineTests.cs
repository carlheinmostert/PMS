using Microsoft.Extensions.Logging.Abstractions;
using PMS.Application.Sync;
using PMS.Application.Sync.DTOs;
using PMS.Application.Sync.Services;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;
using NSubstitute;

namespace PMS.Application.Tests.Sync;

public class ImportEngineTests
{
    private readonly IRepository<Employee> _empRepo = Substitute.For<IRepository<Employee>>();
    private readonly IRepository<Department> _deptRepo = Substitute.For<IRepository<Department>>();
    private readonly IImportDataProvider _provider = Substitute.For<IImportDataProvider>();

    /// <summary>
    /// [IE4] Creates new employee when not found in existing records
    /// </summary>
    [Fact]
    public async Task IE4_Creates_new_employee_when_not_found()
    {
        _empRepo.GetAllAsync().Returns([]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new ImportEmployeeDto("SAGE001", null, "Thandi", "Moyo", "thandi@co.za", "Analyst", "3", DateTime.Parse("2024-01-15"), null, null, null, "0821234567", null, null)
        ]);
        _provider.GetDepartmentsAsync().Returns([]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesCreated);
        await _empRepo.Received(1).AddAsync(Arg.Is<Employee>(e => e.FirstName == "Thandi"));
    }

    /// <summary>
    /// [IE3] Updates existing employee when data changed
    /// </summary>
    [Fact]
    public async Task IE3_Updates_existing_employee_when_data_changed()
    {
        var existing = new Employee
        {
            FirstName = "Old", LastName = "Name", Email = "old@co.za",
            SageEmployeeId = "SAGE001", Title = "Junior"
        };
        _empRepo.GetAllAsync().Returns([existing]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new ImportEmployeeDto("SAGE001", null, "Old", "Name", "old@co.za", "Senior", "4", null, null, null, null, null, null, null)
        ]);
        _provider.GetDepartmentsAsync().Returns([]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesUpdated);
        Assert.Equal("Senior", existing.Title);
    }

    /// <summary>
    /// [DA1] Deactivates employee via status field
    /// </summary>
    [Fact]
    public async Task DA1_Deactivates_employee_via_status_field()
    {
        var existing = new Employee
        {
            FirstName = "Gone", LastName = "Employee", Email = "gone@co.za",
            SageEmployeeId = "SAGE002"
        };
        _empRepo.GetAllAsync().Returns([existing]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new ImportEmployeeDto("SAGE002", null, null, null, null, null, null, null, null, null, null, null, null, "Inactive")
        ]);
        _provider.GetDepartmentsAsync().Returns([]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesDeactivated);
        Assert.True(existing.IsDeleted);
    }

    // --- FK Resolution: Department by name ---

    /// <summary>
    /// [FK1] Resolves department by name
    /// </summary>
    [Fact]
    public async Task FK1_Resolves_department_by_name()
    {
        var dept = new Department { Name = "Engineering" };
        _deptRepo.GetAllAsync().Returns([dept]);
        _empRepo.GetAllAsync().Returns([]);
        _provider.GetDepartmentsAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new ImportEmployeeDto(null, null, "Alice", "Smith", "alice@co.za", null, null, null, "Engineering", null, null, null, null, null)
        ]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesCreated);
        Assert.Empty(result.Errors);
        await _empRepo.Received(1).AddAsync(Arg.Is<Employee>(e => e.DepartmentId == dept.Id));
    }

    /// <summary>
    /// [FK7] Unknown department name produces error
    /// </summary>
    [Fact]
    public async Task FK7_Unknown_department_name_produces_error()
    {
        _deptRepo.GetAllAsync().Returns([]);
        _empRepo.GetAllAsync().Returns([]);
        _provider.GetDepartmentsAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new ImportEmployeeDto(null, null, "Bob", "Jones", "bob@co.za", null, null, null, "NonExistent", null, null, null, null, null)
        ]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesCreated);
        Assert.Single(result.Errors);
        Assert.Contains("NonExistent", result.Errors[0]);
        Assert.Contains("not found", result.Errors[0]);
        // Employee still created but without department
        await _empRepo.Received(1).AddAsync(Arg.Is<Employee>(e => e.DepartmentId == null));
    }

    /// <summary>
    /// [FK5] Ambiguous department name produces error
    /// </summary>
    [Fact]
    public async Task FK5_Ambiguous_department_name_produces_error()
    {
        var dept1 = new Department { Name = "Engineering" };
        var dept2 = new Department { Name = "Engineering" };
        _deptRepo.GetAllAsync().Returns([dept1, dept2]);
        _empRepo.GetAllAsync().Returns([]);
        _provider.GetDepartmentsAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new ImportEmployeeDto(null, null, "Carol", "Lee", "carol@co.za", null, null, null, "Engineering", null, null, null, null, null)
        ]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesCreated);
        Assert.Single(result.Errors);
        Assert.Contains("Ambiguous", result.Errors[0]);
        Assert.Contains("2 matches", result.Errors[0]);
    }

    // --- FK Resolution: Manager by email ---

    /// <summary>
    /// [FK2] Resolves manager by email
    /// </summary>
    [Fact]
    public async Task FK2_Resolves_manager_by_email()
    {
        var manager = new Employee { FirstName = "Jane", LastName = "Boss", Email = "jane@co.za" };
        _empRepo.GetAllAsync().Returns([manager]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetDepartmentsAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new ImportEmployeeDto(null, null, "Dave", "Worker", "dave@co.za", null, null, null, null, "jane@co.za", null, null, null, null)
        ]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesCreated);
        Assert.Empty(result.Errors);
        await _empRepo.Received(1).AddAsync(Arg.Is<Employee>(e => e.ManagerId == manager.Id));
    }

    /// <summary>
    /// [FK6] Unknown manager email produces error
    /// </summary>
    [Fact]
    public async Task FK6_Unknown_manager_email_produces_error()
    {
        _empRepo.GetAllAsync().Returns([]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetDepartmentsAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new ImportEmployeeDto(null, null, "Eve", "Solo", "eve@co.za", null, null, null, null, "nobody@co.za", null, null, null, null)
        ]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesCreated);
        Assert.Single(result.Errors);
        Assert.Contains("nobody@co.za", result.Errors[0]);
        Assert.Contains("not found", result.Errors[0]);
    }

    // --- FK Resolution: Department head by email ---

    /// <summary>
    /// [FK3] Resolves head by email on department
    /// </summary>
    [Fact]
    public async Task FK3_Resolves_head_by_email_on_department()
    {
        var head = new Employee { FirstName = "Zara", LastName = "Head", Email = "zara@co.za" };
        _empRepo.GetAllAsync().Returns([head]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetDepartmentsAsync().Returns([
            new ImportDepartmentDto(null, null, "Sales", null, "zara@co.za")
        ]);
        _provider.GetEmployeesAsync().Returns([]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.DepartmentsCreated);
        Assert.Empty(result.Errors);
        await _deptRepo.Received(1).AddAsync(Arg.Is<Department>(d => d.HeadId == head.Id));
    }

    // --- Cross-phase resolution ---

    /// <summary>
    /// [INTERNAL] Cross-phase: new dept available for employee FK resolution
    /// </summary>
    [Fact]
    public async Task New_department_available_for_employee_resolution()
    {
        _deptRepo.GetAllAsync().Returns([]);
        _empRepo.GetAllAsync().Returns([]);
        _provider.GetDepartmentsAsync().Returns([
            new ImportDepartmentDto(null, null, "NewDept", null, null)
        ]);
        _provider.GetEmployeesAsync().Returns([
            new ImportEmployeeDto(null, null, "Frank", "New", "frank@co.za", null, null, null, "NewDept", null, null, null, null, null)
        ]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.DepartmentsCreated);
        Assert.Equal(1, result.EmployeesCreated);
        Assert.Empty(result.Errors);
        // The employee should reference the newly created department
        await _empRepo.Received(1).AddAsync(Arg.Is<Employee>(e => e.DepartmentId != null));
    }

    // --- Record matching ---

    /// <summary>
    /// [RM1] Matches by id when present
    /// </summary>
    [Fact]
    public async Task RM1_Matches_by_id_when_present()
    {
        var existing = new Employee
        {
            FirstName = "Match", LastName = "ById", Email = "match@co.za",
            Title = "Junior"
        };
        _empRepo.GetAllAsync().Returns([existing]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetDepartmentsAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new ImportEmployeeDto(null, existing.Id, null, null, null, "Senior", null, null, null, null, null, null, null, null)
        ]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesUpdated);
        Assert.Equal("Senior", existing.Title);
    }

    /// <summary>
    /// [RM2] Matches by sage id when no id
    /// </summary>
    [Fact]
    public async Task RM2_Matches_by_sage_id_when_no_id()
    {
        var existing = new Employee
        {
            FirstName = "Match", LastName = "BySage", Email = "sage@co.za",
            SageEmployeeId = "SAGE999", Title = "Junior"
        };
        _empRepo.GetAllAsync().Returns([existing]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetDepartmentsAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new ImportEmployeeDto("SAGE999", null, null, null, null, "Senior", null, null, null, null, null, null, null, null)
        ]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesUpdated);
        Assert.Equal("Senior", existing.Title);
    }

    /// <summary>
    /// [RM3] Creates new when no id or sage id
    /// </summary>
    [Fact]
    public async Task RM3_Creates_new_when_no_id_or_sage_id()
    {
        _empRepo.GetAllAsync().Returns([]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetDepartmentsAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new ImportEmployeeDto(null, null, "Brand", "New", "brand@co.za", null, null, null, null, null, null, null, null, null)
        ]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesCreated);
        Assert.Equal(0, result.EmployeesUpdated);
        await _empRepo.Received(1).AddAsync(Arg.Is<Employee>(e => e.FirstName == "Brand" && e.LastName == "New"));
    }

    // --- Date handling ---

    /// <summary>
    /// [INTERNAL] HireDate comparison uses date-only (ignores time)
    /// </summary>
    [Fact]
    public async Task HireDate_comparison_uses_date_only()
    {
        var existing = new Employee
        {
            FirstName = "Time", LastName = "Test", Email = "time@co.za",
            SageEmployeeId = "SAGE_TIME",
            HireDate = new DateTime(2024, 6, 15, 8, 30, 0) // morning
        };
        _empRepo.GetAllAsync().Returns([existing]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetDepartmentsAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            // Same date but different time (evening) -- should NOT trigger update
            new ImportEmployeeDto("SAGE_TIME", null, null, null, null, null, null, new DateTime(2024, 6, 15, 18, 0, 0), null, null, null, null, null, null)
        ]);

        var engine = new ImportEngine(_empRepo, _deptRepo, NullLogger<ImportEngine>.Instance);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesSkipped);
        Assert.Equal(0, result.EmployeesUpdated);
        await _empRepo.DidNotReceive().UpdateAsync(Arg.Any<Employee>(), Arg.Any<CancellationToken>());
    }
}
