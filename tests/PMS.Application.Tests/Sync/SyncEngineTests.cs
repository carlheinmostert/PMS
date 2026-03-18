using PMS.Application.Sync;
using PMS.Application.Sync.DTOs;
using PMS.Application.Sync.Services;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;
using NSubstitute;

namespace PMS.Application.Tests.Sync;

public class SyncEngineTests
{
    private readonly IRepository<Employee> _empRepo = Substitute.For<IRepository<Employee>>();
    private readonly IRepository<Department> _deptRepo = Substitute.For<IRepository<Department>>();
    private readonly ISyncDataProvider _provider = Substitute.For<ISyncDataProvider>();

    [Fact]
    public async Task Creates_new_employee_when_SageId_not_found()
    {
        _empRepo.GetAllAsync().Returns([]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new SyncEmployeeDto("SAGE001", "Thandi", "Moyo", "thandi@co.za", "Analyst", "3", "0821234567", DateTime.Parse("2024-01-15"), null, null)
        ]);
        _provider.GetDepartmentsAsync().Returns([]);

        var engine = new SyncEngine(_empRepo, _deptRepo);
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
            new SyncEmployeeDto("SAGE001", "Old", "Name", "old@co.za", "Senior", "4", null, null, null, null)
        ]);
        _provider.GetDepartmentsAsync().Returns([]);

        var engine = new SyncEngine(_empRepo, _deptRepo);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesUpdated);
        Assert.Equal("Senior", existing.Title);
    }

    [Fact]
    public async Task Deactivates_employee_missing_from_source()
    {
        var existing = new Employee
        {
            FirstName = "Gone", LastName = "Employee", Email = "gone@co.za",
            SageEmployeeId = "SAGE002"
        };
        _empRepo.GetAllAsync().Returns([existing]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([]);
        _provider.GetDepartmentsAsync().Returns([]);

        var engine = new SyncEngine(_empRepo, _deptRepo);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesDeactivated);
        Assert.True(existing.IsDeleted);
    }
}
