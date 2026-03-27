using PMS.Domain.Entities;
using PMS.Domain.Enums;

namespace PMS.Domain.Tests.Entities;

public class EmployeeTests
{
    /// <summary>
    /// [INTERNAL] New employees default to Employee role
    /// </summary>
    [Fact]
    public void New_employee_has_default_role_Employee()
    {
        var emp = new Employee { FirstName = "John", LastName = "Doe", Email = "john@test.com" };
        Assert.Equal(Role.Employee, emp.Role);
    }

    /// <summary>
    /// [INTERNAL] Flags enum supports Manager+Employee combo
    /// </summary>
    [Fact]
    public void Employee_can_have_multiple_roles_via_flags()
    {
        var emp = new Employee
        {
            FirstName = "Sarah", LastName = "Manager", Email = "sarah@test.com",
            Role = Role.Employee | Role.Manager
        };
        Assert.True(emp.Role.HasFlag(Role.Employee));
        Assert.True(emp.Role.HasFlag(Role.Manager));
        Assert.False(emp.Role.HasFlag(Role.HRAdmin));
    }

    /// <summary>
    /// [INTERNAL] Default preferred channel is Web
    /// </summary>
    [Fact]
    public void Employee_default_preferred_channel_is_Web()
    {
        var emp = new Employee { FirstName = "A", LastName = "B", Email = "a@b.com" };
        Assert.Equal(PreferredChannel.Web, emp.PreferredChannel);
    }

    /// <summary>
    /// [INTERNAL] Soft-delete sets IsDeleted and DeletedAt
    /// </summary>
    [Fact]
    public void Employee_soft_delete_sets_IsDeleted_and_DeletedAt()
    {
        var emp = new Employee { FirstName = "A", LastName = "B", Email = "a@b.com" };
        emp.SoftDelete();
        Assert.True(emp.IsDeleted);
        Assert.NotNull(emp.DeletedAt);
    }

    /// <summary>
    /// [INTERNAL] FullName computed property returns first and last name
    /// </summary>
    [Fact]
    public void Employee_FullName_returns_first_and_last()
    {
        var emp = new Employee { FirstName = "Thabo", LastName = "Molefe", Email = "t@m.com" };
        Assert.Equal("Thabo Molefe", emp.FullName);
    }
}
