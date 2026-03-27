using PMS.Application.Organogram;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;
using NSubstitute;

namespace PMS.Application.Tests.Organogram;

public class GetOrganogramQueryHandlerTests
{
    private readonly IRepository<Employee> _employeeRepo = Substitute.For<IRepository<Employee>>();
    private readonly IRepository<Department> _departmentRepo = Substitute.For<IRepository<Department>>();
    private readonly GetOrganogramQueryHandler _handler;

    public GetOrganogramQueryHandlerTests()
    {
        _handler = new GetOrganogramQueryHandler(_employeeRepo, _departmentRepo);
    }

    /// <summary>
    /// [INTERNAL] Organogram returns employee and department nodes
    /// </summary>
    [Fact]
    public async Task Handle_ReturnsEmployeeAndDepartmentNodes()
    {
        // Arrange
        var deptId = Guid.NewGuid();
        var managerId = Guid.NewGuid();
        var employeeId = Guid.NewGuid();

        var dept = new Department { Id = deptId, Name = "Engineering" };
        var manager = new Employee
        {
            Id = managerId, FirstName = "Sarah", LastName = "Chen",
            Title = "Director", DepartmentId = deptId, Role = Role.DepartmentHead
        };
        dept.HeadId = managerId;
        var employee = new Employee
        {
            Id = employeeId, FirstName = "James", LastName = "Nkosi",
            Title = "Developer", DepartmentId = deptId, ManagerId = managerId,
            Role = Role.Employee
        };

        _departmentRepo.FindAsync(Arg.Any<System.Linq.Expressions.Expression<Func<Department, bool>>>(),
            Arg.Any<CancellationToken>(),
            Arg.Any<System.Linq.Expressions.Expression<Func<Department, object>>[]>())
            .Returns(new List<Department> { dept });

        _employeeRepo.FindAsync(Arg.Any<System.Linq.Expressions.Expression<Func<Employee, bool>>>(),
            Arg.Any<CancellationToken>(),
            Arg.Any<System.Linq.Expressions.Expression<Func<Employee, object>>[]>())
            .Returns(new List<Employee> { manager, employee });

        var query = new GetOrganogramQuery(null, null);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.Count >= 3); // 1 dept + 2 employees
        Assert.Contains(result, n => n.NodeType == "department" && n.Name == "Engineering");
        Assert.Contains(result, n => n.NodeType == "employee" && n.Name == "Sarah Chen");
        Assert.Contains(result, n => n.NodeType == "employee" && n.Name == "James Nkosi" && n.ParentId == managerId);
    }

    /// <summary>
    /// [INTERNAL] Department head flag set correctly from HeadId
    /// </summary>
    [Fact]
    public async Task Handle_SetsIsDepartmentHead_WhenEmployeeIsHead()
    {
        var deptId = Guid.NewGuid();
        var headId = Guid.NewGuid();

        var dept = new Department { Id = deptId, Name = "HR", HeadId = headId };
        var head = new Employee
        {
            Id = headId, FirstName = "Thandi", LastName = "Moyo",
            Title = "HR Director", DepartmentId = deptId, Role = Role.DepartmentHead
        };

        _departmentRepo.FindAsync(Arg.Any<System.Linq.Expressions.Expression<Func<Department, bool>>>(),
            Arg.Any<CancellationToken>(),
            Arg.Any<System.Linq.Expressions.Expression<Func<Department, object>>[]>())
            .Returns(new List<Department> { dept });

        _employeeRepo.FindAsync(Arg.Any<System.Linq.Expressions.Expression<Func<Employee, bool>>>(),
            Arg.Any<CancellationToken>(),
            Arg.Any<System.Linq.Expressions.Expression<Func<Employee, object>>[]>())
            .Returns(new List<Employee> { head });

        var result = await _handler.Handle(new GetOrganogramQuery(null, null), CancellationToken.None);

        var headNode = result.First(n => n.NodeType == "employee" && n.Name == "Thandi Moyo");
        Assert.True(headNode.IsDepartmentHead);
    }
}
