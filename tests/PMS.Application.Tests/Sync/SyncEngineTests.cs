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

    [Fact]
    public async Task Creates_new_employee_when_not_found()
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

    [Fact]
    public async Task Updates_existing_employee_when_data_changed()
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

    [Fact]
    public async Task Deactivates_employee_via_status_field()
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
}
